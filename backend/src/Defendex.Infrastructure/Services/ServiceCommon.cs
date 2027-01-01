using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Defendex.Infrastructure.Services;

internal static class ServiceCommon
{
    public static Guid RequireEnvironment(ActorContext actor) =>
        actor.EnvironmentId ?? throw new NotFoundException("No environment is assigned to this account.");

    public static (int Page, int PageSize) NormalizePaging(int page, int pageSize) =>
        (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

    public static AlertListItemDto ToListItem(SecurityAlert alert) => new(
        alert.Id,
        alert.OccurredAtUtc,
        alert.IngestedAtUtc,
        alert.Source,
        alert.SourceSeverityLevel,
        alert.Priority,
        alert.RuleId,
        alert.RuleDescription,
        alert.RuleGroups,
        alert.AssetId,
        alert.Asset?.Name,
        alert.Status,
        alert.AssigneeId,
        alert.AssigneeName,
        alert.Disposition);

    public static IncidentListItemDto ToListItem(Incident incident) => new(
        incident.Id,
        incident.Title,
        incident.Summary,
        incident.Severity,
        incident.Status,
        incident.OwnerId,
        incident.OwnerName,
        incident.CreatedAtUtc,
        incident.UpdatedAtUtc,
        incident.IncidentAlerts.Count,
        incident.IncidentAssets.Count);

    public static async Task WriteAuditAsync(
        DefendexDbContext db, ActorContext? actor, string action, string targetType,
        string? targetId, string outcome, CancellationToken cancellationToken)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            EnvironmentId = actor?.EnvironmentId,
            ActorId = actor?.UserId,
            ActorName = actor?.DisplayName ?? "system",
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Outcome = outcome,
            CorrelationId = actor?.CorrelationId,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public static async Task<PagedResult<T>> PageAsync<T>(
        IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<T>(items, page, pageSize, total);
    }
}
