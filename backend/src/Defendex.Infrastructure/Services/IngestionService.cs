using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Defendex.Infrastructure.Services;

/// <summary>
/// Idempotent telemetry ingestion: deduplicates by fingerprint, preserves
/// source severity/provenance, records a SyncRun and updates integration
/// health/checkpoint (SDS sections 11.1 and 11.4).
/// </summary>
public sealed class TelemetryIngestionService(
    DefendexDbContext db,
    ILogger<TelemetryIngestionService> logger) : ITelemetryIngestionService
{
    public async Task<IngestionResult> IngestAlertsAsync(
        Guid environmentId,
        string source,
        IReadOnlyList<NormalizedAlert> alerts,
        string? checkpoint,
        CancellationToken cancellationToken)
    {
        var integration = await db.Integrations
            .FirstOrDefaultAsync(
                i => i.EnvironmentId == environmentId && i.Type == source, cancellationToken);
        if (integration is null)
        {
            integration = new Integration
            {
                EnvironmentId = environmentId,
                Name = source,
                Type = source,
                Health = IntegrationHealth.NotConfigured
            };
            db.Integrations.Add(integration);
            await db.SaveChangesAsync(cancellationToken);
        }

        var run = new SyncRun
        {
            IntegrationId = integration.Id,
            StartedAtUtc = DateTime.UtcNow,
            Status = SyncRunStatus.Running,
            FetchedCount = alerts.Count,
            Checkpoint = checkpoint
        };
        db.SyncRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        var accepted = 0;
        var deduplicated = 0;
        var rejected = 0;

        try
        {
            var fingerprints = alerts
                .Select(a => AlertFingerprint.Compute(
                    a.Source, a.SourceAlertId, a.RuleId, a.AssetSourceId, a.OccurredAtUtc))
                .ToList();
            var existing = await db.Alerts.AsNoTracking()
                .Where(a => fingerprints.Contains(a.DedupFingerprint))
                .Select(a => a.DedupFingerprint)
                .ToListAsync(cancellationToken);
            var seen = new HashSet<string>(existing);

            var assetsBySourceId = await db.Assets
                .Where(a => a.EnvironmentId == environmentId)
                .ToDictionaryAsync(a => a.SourceAgentId, cancellationToken);

            foreach (var normalized in alerts)
            {
                if (string.IsNullOrWhiteSpace(normalized.RuleDescription) &&
                    string.IsNullOrWhiteSpace(normalized.RuleId))
                {
                    rejected++;
                    continue;
                }

                var fingerprint = AlertFingerprint.Compute(
                    normalized.Source, normalized.SourceAlertId, normalized.RuleId,
                    normalized.AssetSourceId, normalized.OccurredAtUtc);
                if (!seen.Add(fingerprint))
                {
                    deduplicated++;
                    continue;
                }

                AgentAsset? asset = null;
                if (!string.IsNullOrWhiteSpace(normalized.AssetSourceId))
                {
                    if (!assetsBySourceId.TryGetValue(normalized.AssetSourceId, out asset))
                    {
                        asset = new AgentAsset
                        {
                            EnvironmentId = environmentId,
                            SourceAgentId = normalized.AssetSourceId,
                            Name = normalized.AssetName ?? normalized.AssetSourceId,
                            Platform = "Unknown",
                            Group = "default",
                            ConnectionState = AgentConnectionState.Unknown,
                            LastSeenUtc = normalized.OccurredAtUtc
                        };
                        db.Assets.Add(asset);
                        assetsBySourceId[normalized.AssetSourceId] = asset;
                    }
                }

                db.Alerts.Add(new SecurityAlert
                {
                    EnvironmentId = environmentId,
                    IntegrationId = integration.Id,
                    AssetId = asset?.Id,
                    Source = normalized.Source,
                    SourceAlertId = normalized.SourceAlertId,
                    SourceReference = normalized.SourceReference,
                    OccurredAtUtc = DateTime.SpecifyKind(normalized.OccurredAtUtc, DateTimeKind.Utc),
                    IngestedAtUtc = DateTime.UtcNow,
                    SourceSeverityLevel = normalized.SourceSeverityLevel,
                    Priority = PriorityMappingPolicy.MapWazuhRuleLevel(normalized.SourceSeverityLevel),
                    PriorityMappingVersion = PriorityMappingPolicy.CurrentVersion,
                    RuleId = normalized.RuleId,
                    RuleDescription = normalized.RuleDescription,
                    RuleGroupsCsv = string.Join(";", normalized.RuleGroups),
                    Status = AlertWorkflowStatus.New,
                    DedupFingerprint = fingerprint
                });
                accepted++;
            }

            run.AcceptedCount = accepted;
            run.DeduplicatedCount = deduplicated;
            run.RejectedCount = rejected;
            run.CompletedAtUtc = DateTime.UtcNow;
            run.Status = rejected > 0 ? SyncRunStatus.PartiallySucceeded : SyncRunStatus.Succeeded;

            integration.Health = IntegrationHealth.Connected;
            integration.LastSyncUtc = DateTime.UtcNow;
            integration.LastError = null;
            integration.Checkpoint = checkpoint ?? integration.Checkpoint;
            integration.UpdatedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Ingestion from {Source}: fetched {Fetched}, accepted {Accepted}, deduplicated {Deduplicated}, rejected {Rejected}.",
                source, alerts.Count, accepted, deduplicated, rejected);
            return new IngestionResult(alerts.Count, accepted, deduplicated, rejected, run.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            run.Status = SyncRunStatus.Failed;
            run.CompletedAtUtc = DateTime.UtcNow;
            run.ErrorSummary = "Ingestion failed; see application logs.";
            integration.Health = IntegrationHealth.Degraded;
            integration.LastError = "Last ingestion failed; see application logs.";
            integration.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None);
            logger.LogError(exception, "Telemetry ingestion from {Source} failed.", source);
            throw;
        }
    }

    public async Task<int> UpsertAgentsAsync(
        Guid environmentId, IReadOnlyList<NormalizedAgent> agents, CancellationToken cancellationToken)
    {
        var existing = await db.Assets
            .Where(a => a.EnvironmentId == environmentId)
            .ToDictionaryAsync(a => a.SourceAgentId, cancellationToken);

        foreach (var agent in agents)
        {
            if (existing.TryGetValue(agent.SourceAgentId, out var asset))
            {
                asset.Name = agent.Name;
                asset.Platform = agent.Platform;
                asset.Group = agent.Group;
                asset.ConnectionState = agent.ConnectionState;
                asset.LastSeenUtc = agent.LastSeenUtc;
                asset.AgentVersion = agent.AgentVersion;
                asset.UpdatedAtUtc = DateTime.UtcNow;
            }
            else
            {
                db.Assets.Add(new AgentAsset
                {
                    EnvironmentId = environmentId,
                    SourceAgentId = agent.SourceAgentId,
                    Name = agent.Name,
                    Platform = agent.Platform,
                    Group = agent.Group,
                    ConnectionState = agent.ConnectionState,
                    LastSeenUtc = agent.LastSeenUtc,
                    AgentVersion = agent.AgentVersion
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return agents.Count;
    }
}
