using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Defendex.Infrastructure.Services;

public sealed class ReportService(DefendexDbContext db) : IReportService
{
    public async Task<AlertReportDto> GetAlertReportAsync(
        ActorContext actor, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken)
    {
        var alerts = ScopedAlerts(actor, fromUtc, toUtc, priority: null);
        var rows = await alerts
            .Select(a => new
            {
                a.Priority,
                a.Status,
                AssetName = a.Asset != null ? a.Asset.Name : "Unassigned asset",
                a.RuleGroupsCsv
            })
            .ToListAsync(cancellationToken);

        return new AlertReportDto(
            rows.Count,
            rows.GroupBy(r => r.Priority.ToString())
                .Select(g => new CountByKeyDto(g.Key, g.Count()))
                .OrderByDescending(x => x.Count).ToList(),
            rows.GroupBy(r => r.Status.ToString())
                .Select(g => new CountByKeyDto(g.Key, g.Count()))
                .OrderByDescending(x => x.Count).ToList(),
            rows.GroupBy(r => r.AssetName)
                .Select(g => new CountByKeyDto(g.Key, g.Count()))
                .OrderByDescending(x => x.Count).Take(20).ToList(),
            rows.SelectMany(r => r.RuleGroupsCsv.Split(
                    ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .GroupBy(g => g)
                .Select(g => new CountByKeyDto(g.Key, g.Count()))
                .OrderByDescending(x => x.Count).Take(20).ToList());
    }

    public async Task<IReadOnlyList<AlertExportRow>> ExportAlertsAsync(
        ActorContext actor, DateTime? fromUtc, DateTime? toUtc, DefendexPriority? priority,
        CancellationToken cancellationToken)
    {
        var rows = await ScopedAlerts(actor, fromUtc, toUtc, priority)
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(5000)
            .Select(a => new AlertExportRow(
                a.OccurredAtUtc, a.Source, a.SourceSeverityLevel, a.Priority, a.RuleId,
                a.RuleDescription, a.Asset != null ? a.Asset.Name : null, a.Status,
                a.AssigneeName, a.Disposition))
            .ToListAsync(cancellationToken);

        await ServiceCommon.WriteAuditAsync(
            db, actor, "report.export", "SecurityAlert", null, "Succeeded", cancellationToken);
        return rows;
    }

    private IQueryable<SecurityAlert> ScopedAlerts(
        ActorContext actor, DateTime? fromUtc, DateTime? toUtc, DefendexPriority? priority)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var query = db.Alerts.AsNoTracking().Where(a => a.EnvironmentId == environmentId);
        if (fromUtc is { } from)
        {
            query = query.Where(a => a.OccurredAtUtc >= from);
        }

        if (toUtc is { } to)
        {
            query = query.Where(a => a.OccurredAtUtc <= to);
        }

        if (priority is { } priorityFilter)
        {
            query = query.Where(a => a.Priority == priorityFilter);
        }

        return query;
    }
}

public sealed class AuditService(DefendexDbContext db) : IAuditService
{
    public async Task<PagedResult<AuditEventDto>> ListAsync(
        ActorContext actor, int page, int pageSize, string? action, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var (normalizedPage, normalizedSize) = ServiceCommon.NormalizePaging(page, pageSize);

        var query = db.AuditEvents.AsNoTracking()
            .Where(a => a.EnvironmentId == environmentId || a.EnvironmentId == null);
        if (!string.IsNullOrWhiteSpace(action))
        {
            var term = action.Trim();
            query = query.Where(a => a.Action.Contains(term));
        }

        var ordered = query.OrderByDescending(a => a.CreatedAtUtc);
        var total = await ordered.CountAsync(cancellationToken);
        var entities = await ordered
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditEventDto>(
            entities.Select(a => new AuditEventDto(
                a.Id, a.ActorName, a.Action, a.TargetType, a.TargetId, a.Outcome,
                a.CreatedAtUtc, a.CorrelationId)).ToList(),
            normalizedPage, normalizedSize, total);
    }

    public Task RecordAsync(
        ActorContext? actor, string action, string targetType, string? targetId, string outcome,
        CancellationToken cancellationToken) =>
        ServiceCommon.WriteAuditAsync(db, actor, action, targetType, targetId, outcome, cancellationToken);
}
