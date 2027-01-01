using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Defendex.Infrastructure.Services;

public sealed class AlertService(DefendexDbContext db) : IAlertService
{
    public async Task<PagedResult<AlertListItemDto>> ListAsync(
        ActorContext actor, AlertQuery query, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var (page, pageSize) = ServiceCommon.NormalizePaging(query.Page, query.PageSize);

        var alerts = db.Alerts.AsNoTracking()
            .Include(a => a.Asset)
            .Where(a => a.EnvironmentId == environmentId);

        if (query.Priority is { } priority)
        {
            alerts = alerts.Where(a => a.Priority == priority);
        }

        if (query.Status is { } status)
        {
            alerts = alerts.Where(a => a.Status == status);
        }

        if (query.AssetId is { } assetId)
        {
            alerts = alerts.Where(a => a.AssetId == assetId);
        }

        if (query.AssigneeId is { } assigneeId)
        {
            alerts = alerts.Where(a => a.AssigneeId == assigneeId);
        }

        if (query.FromUtc is { } from)
        {
            alerts = alerts.Where(a => a.OccurredAtUtc >= from);
        }

        if (query.ToUtc is { } to)
        {
            alerts = alerts.Where(a => a.OccurredAtUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            alerts = alerts.Where(a =>
                a.RuleDescription.Contains(term) ||
                a.RuleId.Contains(term) ||
                a.RuleGroupsCsv.Contains(term) ||
                (a.Asset != null && a.Asset.Name.Contains(term)));
        }

        var ordered = alerts.OrderByDescending(a => a.OccurredAtUtc);
        var total = await ordered.CountAsync(cancellationToken);
        var entities = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<AlertListItemDto>(
            entities.Select(ServiceCommon.ToListItem).ToList(), page, pageSize, total);
    }

    public async Task<AlertDetailDto> GetAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken)
    {
        var alert = await LoadAsync(actor, id, tracking: false, cancellationToken);
        return ToDetail(alert);
    }

    public async Task<AlertDetailDto> AcknowledgeAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken)
    {
        var alert = await LoadAsync(actor, id, tracking: true, cancellationToken);
        if (!AlertWorkflow.CanTransition(alert.Status, AlertWorkflowStatus.Acknowledged))
        {
            throw new DomainRuleException($"Alert in state {alert.Status} cannot be acknowledged.");
        }

        alert.Status = AlertWorkflowStatus.Acknowledged;
        alert.AcknowledgedAtUtc = DateTime.UtcNow;
        alert.AssigneeId ??= actor.UserId;
        alert.AssigneeName ??= actor.DisplayName;
        alert.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "alert.acknowledge", "SecurityAlert", id.ToString(), "Succeeded", cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    public async Task<AlertDetailDto> AssignAsync(
        ActorContext actor, Guid id, Guid? assigneeId, CancellationToken cancellationToken)
    {
        var alert = await LoadAsync(actor, id, tracking: true, cancellationToken);
        if (assigneeId is { } targetId)
        {
            var assignee = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == targetId && u.IsActive, cancellationToken)
                ?? throw new NotFoundException("Assignee not found or inactive.");
            alert.AssigneeId = assignee.Id;
            alert.AssigneeName = assignee.DisplayName;
            if (alert.Status is AlertWorkflowStatus.New or AlertWorkflowStatus.Acknowledged)
            {
                alert.Status = AlertWorkflowStatus.Assigned;
            }
        }
        else
        {
            alert.AssigneeId = null;
            alert.AssigneeName = null;
        }

        alert.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "alert.assign", "SecurityAlert", id.ToString(), "Succeeded", cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    public async Task<AlertDetailDto> AddNoteAsync(
        ActorContext actor, Guid id, string body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainRuleException("Note body is required.");
        }

        var alert = await LoadAsync(actor, id, tracking: true, cancellationToken);
        db.AlertNotes.Add(new AlertNote
        {
            AlertId = alert.Id,
            AuthorId = actor.UserId,
            AuthorName = actor.DisplayName,
            Body = body.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });
        alert.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    public async Task<AlertDetailDto> SetDispositionAsync(
        ActorContext actor, Guid id, AlertDisposition disposition, CancellationToken cancellationToken)
    {
        var alert = await LoadAsync(actor, id, tracking: true, cancellationToken);
        alert.Disposition = disposition;
        alert.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "alert.disposition", "SecurityAlert", id.ToString(), "Succeeded", cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    private async Task<SecurityAlert> LoadAsync(
        ActorContext actor, Guid id, bool tracking, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        IQueryable<SecurityAlert> query = db.Alerts;
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        query = query
            .Include(a => a.Asset)
            .Include(a => a.Notes)
            .Include(a => a.IncidentAlerts);

        // Scope check is part of the query: guessing an id outside the
        // actor's environment returns not-found, never the record.
        return await query.FirstOrDefaultAsync(
                   a => a.Id == id && a.EnvironmentId == environmentId, cancellationToken)
               ?? throw new NotFoundException("Alert not found.");
    }

    private static AlertDetailDto ToDetail(SecurityAlert alert) => new(
        alert.Id,
        alert.OccurredAtUtc,
        alert.IngestedAtUtc,
        alert.Source,
        alert.SourceAlertId,
        alert.SourceReference,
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
        alert.Disposition,
        alert.Notes.OrderBy(n => n.CreatedAtUtc)
            .Select(n => new AlertNoteDto(n.Id, n.AuthorName, n.Body, n.CreatedAtUtc))
            .ToList(),
        alert.IncidentAlerts.Select(x => x.IncidentId).ToList());
}
