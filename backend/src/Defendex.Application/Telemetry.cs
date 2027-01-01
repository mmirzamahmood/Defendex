using Defendex.Domain;

namespace Defendex.Application;

/// <summary>Normalized alert produced by a telemetry adapter, before persistence.</summary>
public sealed record NormalizedAlert(
    string Source,
    string? SourceAlertId,
    string? SourceReference,
    DateTime OccurredAtUtc,
    int? SourceSeverityLevel,
    string RuleId,
    string RuleDescription,
    IReadOnlyList<string> RuleGroups,
    string? AssetSourceId,
    string? AssetName);

/// <summary>Normalized agent/asset produced by a telemetry adapter.</summary>
public sealed record NormalizedAgent(
    string SourceAgentId,
    string Name,
    string Platform,
    string Group,
    AgentConnectionState ConnectionState,
    DateTime? LastSeenUtc,
    string AgentVersion);

public sealed record IngestionResult(
    int Fetched, int Accepted, int Deduplicated, int Rejected, Guid SyncRunId);

/// <summary>
/// Reads alert documents from the Wazuh Indexer (OpenSearch, wazuh-alerts-*).
/// Alert documents do not live in the Wazuh manager API.
/// </summary>
public interface IWazuhIndexerClient
{
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<NormalizedAlert>> SearchAlertsAsync(
        DateTime fromUtc, int maxResults, CancellationToken cancellationToken);
}

/// <summary>Reads agent inventory/health from the Wazuh manager API (JWT auth).</summary>
public interface IWazuhManagerClient
{
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<NormalizedAgent>> GetAgentsAsync(CancellationToken cancellationToken);
}

/// <summary>Deterministic synthetic telemetry for demo mode; clearly labelled as synthetic.</summary>
public interface ISyntheticTelemetryAdapter
{
    IReadOnlyList<NormalizedAlert> GenerateAlerts(DateTime nowUtc, int count);
    IReadOnlyList<NormalizedAgent> GenerateAgents(DateTime nowUtc, int count);
}

public interface ITelemetryIngestionService
{
    Task<IngestionResult> IngestAlertsAsync(
        Guid environmentId,
        string source,
        IReadOnlyList<NormalizedAlert> alerts,
        string? checkpoint,
        CancellationToken cancellationToken);

    Task<int> UpsertAgentsAsync(
        Guid environmentId, IReadOnlyList<NormalizedAgent> agents, CancellationToken cancellationToken);
}

/// <summary>Wazuh connection settings. Passwords come from environment variables or user-secrets only.</summary>
public sealed class WazuhOptions
{
    public const string SectionName = "Wazuh";
    public bool Enabled { get; set; }
    public string IndexerUrl { get; set; } = string.Empty;
    public string IndexerUsername { get; set; } = string.Empty;
    public string IndexerPassword { get; set; } = string.Empty;
    public string ManagerUrl { get; set; } = string.Empty;
    public string ManagerUsername { get; set; } = string.Empty;
    public string ManagerPassword { get; set; } = string.Empty;
    public int PollIntervalSeconds { get; set; } = 300;
    public int MaxAlertsPerSync { get; set; } = 500;
    public int TimeoutSeconds { get; set; } = 30;
}
