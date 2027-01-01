using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Defendex.Infrastructure.Services;

public sealed class DashboardService(DefendexDbContext db) : IDashboardService
{
    private static readonly AlertWorkflowStatus[] OpenStatuses =
    [
        AlertWorkflowStatus.New, AlertWorkflowStatus.Acknowledged, AlertWorkflowStatus.Assigned,
        AlertWorkflowStatus.Investigating, AlertWorkflowStatus.NeedsEscalation,
        AlertWorkflowStatus.LinkedToIncident
    ];

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        ActorContext actor, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var now = DateTime.UtcNow;
        var alerts = db.Alerts.AsNoTracking().Where(a => a.EnvironmentId == environmentId);

        var alertsLast24h = await alerts.CountAsync(
            a => a.OccurredAtUtc >= now.AddHours(-24), cancellationToken);
        var criticalOpen = await alerts.CountAsync(
            a => a.Priority == DefendexPriority.Critical && OpenStatuses.Contains(a.Status),
            cancellationToken);
        var highOpen = await alerts.CountAsync(
            a => a.Priority == DefendexPriority.High && OpenStatuses.Contains(a.Status),
            cancellationToken);
        var openIncidents = await db.Incidents.AsNoTracking().CountAsync(
            i => i.EnvironmentId == environmentId && i.Status != IncidentStatus.Closed &&
                 i.Status != IncidentStatus.Resolved, cancellationToken);
        var affectedAssets = await alerts
            .Where(a => OpenStatuses.Contains(a.Status) && a.AssetId != null)
            .Select(a => a.AssetId).Distinct().CountAsync(cancellationToken);

        var assets = db.Assets.AsNoTracking().Where(a => a.EnvironmentId == environmentId);
        var totalAssets = await assets.CountAsync(cancellationToken);
        var healthyAssets = await assets.CountAsync(
            a => a.ConnectionState == AgentConnectionState.Active &&
                 a.LastSeenUtc >= now.AddHours(-1), cancellationToken);
        var staleAssets = totalAssets - healthyAssets;

        var integrations = await db.Integrations.AsNoTracking()
            .Where(i => i.EnvironmentId == environmentId)
            .ToListAsync(cancellationToken);
        var health = integrations.Any(i => i.Health == IntegrationHealth.Connected)
            ? IntegrationHealth.Connected
            : integrations.Any(i => i.Health == IntegrationHealth.Degraded)
                ? IntegrationHealth.Degraded
                : integrations.Any(i => i.Health == IntegrationHealth.Unavailable)
                    ? IntegrationHealth.Unavailable
                    : IntegrationHealth.NotConfigured;
        var lastSync = integrations
            .Where(i => i.LastSyncUtc != null)
            .Select(i => i.LastSyncUtc)
            .Max();

        var distribution = await alerts
            .GroupBy(a => a.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var severityDistribution = Enum.GetValues<DefendexPriority>()
            .Select(p => new SeverityCountDto(
                p, distribution.FirstOrDefault(d => d.Priority == p)?.Count ?? 0))
            .ToList();

        var recentAlertEntities = await alerts
            .Include(a => a.Asset)
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(8)
            .ToListAsync(cancellationToken);
        // Management viewers see aggregates only, never alert-level detail.
        var recentAlerts = actor.IsInRole(DefendexRoles.ManagementViewer) &&
                           !actor.IsAdministrator &&
                           !actor.IsInRole(DefendexRoles.SecurityLead) &&
                           !actor.IsInRole(DefendexRoles.SecurityAnalyst) &&
                           !actor.IsInRole(DefendexRoles.Auditor)
            ? []
            : recentAlertEntities.Select(ServiceCommon.ToListItem).ToList();

        var recentIncidentEntities = await db.Incidents.AsNoTracking()
            .Include(i => i.IncidentAlerts)
            .Include(i => i.IncidentAssets)
            .Where(i => i.EnvironmentId == environmentId)
            .OrderByDescending(i => i.UpdatedAtUtc)
            .Take(5)
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            alertsLast24h, criticalOpen, highOpen, openIncidents, affectedAssets,
            totalAssets, healthyAssets, staleAssets, health, lastSync,
            severityDistribution, recentAlerts,
            recentIncidentEntities.Select(ServiceCommon.ToListItem).ToList());
    }

    public async Task<IReadOnlyList<AlertTrendPointDto>> GetAlertTrendsAsync(
        ActorContext actor, int days, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var boundedDays = Math.Clamp(days, 1, 90);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = today.AddDays(-(boundedDays - 1)).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var rows = await db.Alerts.AsNoTracking()
            .Where(a => a.EnvironmentId == environmentId && a.OccurredAtUtc >= from)
            .Select(a => new { a.OccurredAtUtc, a.Priority })
            .ToListAsync(cancellationToken);

        var points = new List<AlertTrendPointDto>();
        for (var offset = 0; offset < boundedDays; offset++)
        {
            var date = today.AddDays(-(boundedDays - 1) + offset);
            var dayRows = rows.Where(r => DateOnly.FromDateTime(r.OccurredAtUtc) == date).ToList();
            points.Add(new AlertTrendPointDto(
                date,
                dayRows.Count,
                dayRows.Count(r => r.Priority == DefendexPriority.Critical),
                dayRows.Count(r => r.Priority == DefendexPriority.High)));
        }

        return points;
    }
}
