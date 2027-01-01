using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Defendex.Worker;

/// <summary>
/// Bounded Wazuh synchronization. When Wazuh is disabled the worker logs
/// once and idles; it never invents telemetry. Failures back off
/// exponentially up to a cap instead of hammering the upstream.
/// </summary>
public sealed class WazuhSyncWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<WazuhOptions> options,
    ILogger<WazuhSyncWorker> logger) : BackgroundService
{
    private readonly WazuhOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation(
                "Wazuh integration is disabled (Wazuh:Enabled=false). Worker idling; " +
                "demo data comes from the synthetic seed only.");
            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Clamp(_options.PollIntervalSeconds, 30, 3600));
        var consecutiveFailures = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncOnceAsync(stoppingToken);
                consecutiveFailures = 0;
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                consecutiveFailures++;
                var backoff = TimeSpan.FromSeconds(
                    Math.Min(900, interval.TotalSeconds * Math.Pow(2, Math.Min(consecutiveFailures, 4))));
                logger.LogError(
                    exception,
                    "Wazuh sync failed (attempt {Attempt}). Backing off for {Backoff}.",
                    consecutiveFailures, backoff);
                await Task.Delay(backoff, stoppingToken);
            }
        }
    }

    private async Task SyncOnceAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DefendexDbContext>();
        var indexer = scope.ServiceProvider.GetRequiredService<IWazuhIndexerClient>();
        var manager = scope.ServiceProvider.GetRequiredService<IWazuhManagerClient>();
        var ingestion = scope.ServiceProvider.GetRequiredService<ITelemetryIngestionService>();

        var environment = await db.Environments.AsNoTracking()
            .OrderBy(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (environment is null)
        {
            logger.LogWarning("No environment exists yet; skipping Wazuh sync.");
            return;
        }

        var integration = await db.Integrations.AsNoTracking()
            .FirstOrDefaultAsync(
                i => i.EnvironmentId == environment.Id && i.Type == "Wazuh", cancellationToken);
        var fromUtc = integration?.LastSyncUtc?.AddMinutes(-5)
                      ?? DateTime.UtcNow.AddHours(-24);

        var agents = await manager.GetAgentsAsync(cancellationToken);
        await ingestion.UpsertAgentsAsync(environment.Id, agents, cancellationToken);

        var alerts = await indexer.SearchAlertsAsync(
            fromUtc, _options.MaxAlertsPerSync, cancellationToken);
        var checkpoint = alerts.Count > 0
            ? alerts.Max(a => a.OccurredAtUtc).ToString("O")
            : fromUtc.ToString("O");
        var result = await ingestion.IngestAlertsAsync(
            environment.Id, "Wazuh", alerts, checkpoint, cancellationToken);

        logger.LogInformation(
            "Wazuh sync complete: {Agents} agents, alerts fetched {Fetched}, accepted {Accepted}, deduplicated {Deduplicated}.",
            agents.Count, result.Fetched, result.Accepted, result.Deduplicated);
    }
}
