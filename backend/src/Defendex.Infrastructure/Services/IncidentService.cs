using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Defendex.Infrastructure.Services;

public sealed class IncidentService(DefendexDbContext db) : IIncidentService
{
    public async Task<PagedResult<IncidentListItemDto>> ListAsync(
        ActorContext actor, IncidentStatus? status, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var (normalizedPage, normalizedSize) = ServiceCommon.NormalizePaging(page, pageSize);

        var incidents = db.Incidents.AsNoTracking()
            .Include(i => i.IncidentAlerts)
            .Include(i => i.IncidentAssets)
            .Where(i => i.EnvironmentId == environmentId);

        if (status is { } statusFilter)
        {
            incidents = incidents.Where(i => i.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            incidents = incidents.Where(i => i.Title.Contains(term) || i.Summary.Contains(term));
        }

        var ordered = incidents.OrderByDescending(i => i.UpdatedAtUtc);
        var total = await ordered.CountAsync(cancellationToken);
        var entities = await ordered
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<IncidentListItemDto>(
            entities.Select(ServiceCommon.ToListItem).ToList(), normalizedPage, normalizedSize, total);
    }

    public async Task<IncidentDetailDto> GetAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(actor, id, tracking: false, cancellationToken);
        return ToDetail(incident);
    }

    public async Task<IncidentDetailDto> CreateAsync(
        ActorContext actor, CreateIncidentRequest request, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new DomainRuleException("Incident title is required.");
        }

        var incident = new Incident
        {
            EnvironmentId = environmentId,
            Title = request.Title.Trim(),
            Summary = request.Summary?.Trim() ?? string.Empty,
            Severity = request.Severity,
            Status = IncidentStatus.New,
            OwnerId = actor.UserId,
            OwnerName = actor.DisplayName,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Incidents.Add(incident);
        AddActivity(incident, actor, "incident.created", "Incident created.");

        if (request.AlertIds is { Count: > 0 })
        {
            var alerts = await db.Alerts
                .Where(a => request.AlertIds.Contains(a.Id) && a.EnvironmentId == environmentId)
                .ToListAsync(cancellationToken);
            foreach (var alert in alerts)
            {
                LinkAlert(incident, alert);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "incident.create", "Incident", incident.Id.ToString(), "Succeeded", cancellationToken);
        return await GetAsync(actor, incident.Id, cancellationToken);
    }

    public async Task<IncidentDetailDto> LinkAlertAsync(
        ActorContext actor, Guid id, Guid alertId, CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(actor, id, tracking: true, cancellationToken);
        var alert = await db.Alerts.FirstOrDefaultAsync(
                        a => a.Id == alertId && a.EnvironmentId == incident.EnvironmentId,
                        cancellationToken)
                    ?? throw new NotFoundException("Alert not found.");
        if (incident.IncidentAlerts.All(x => x.AlertId != alertId))
        {
            LinkAlert(incident, alert);
            AddActivity(incident, actor, "incident.alert_linked",
                $"Alert {alert.RuleId} on {alert.Asset?.Name ?? "unknown asset"} linked.");
            incident.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        return await GetAsync(actor, id, cancellationToken);
    }

    public async Task<IncidentDetailDto> TransitionAsync(
        ActorContext actor, Guid id, IncidentStatus status, string? reason,
        CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(actor, id, tracking: true, cancellationToken);
        IncidentWorkflow.ValidateTransition(incident.Status, status, reason);
        var previous = incident.Status;
        incident.Status = status;
        incident.UpdatedAtUtc = DateTime.UtcNow;
        incident.ClosedAtUtc = status == IncidentStatus.Closed ? DateTime.UtcNow : null;
        AddActivity(incident, actor, "incident.transition",
            $"{previous} -> {status}" + (string.IsNullOrWhiteSpace(reason) ? "." : $": {reason.Trim()}"));
        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "incident.transition", "Incident", id.ToString(), "Succeeded", cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    public async Task<IncidentDetailDto> AddNoteAsync(
        ActorContext actor, Guid id, string body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainRuleException("Note body is required.");
        }

        var incident = await LoadAsync(actor, id, tracking: true, cancellationToken);
        AddActivity(incident, actor, "incident.note", body.Trim());
        incident.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    public async Task<IncidentDetailDto> AssignAsync(
        ActorContext actor, Guid id, Guid? ownerId, CancellationToken cancellationToken)
    {
        var incident = await LoadAsync(actor, id, tracking: true, cancellationToken);
        if (ownerId is { } targetId)
        {
            var owner = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == targetId && u.IsActive, cancellationToken)
                ?? throw new NotFoundException("Owner not found or inactive.");
            incident.OwnerId = owner.Id;
            incident.OwnerName = owner.DisplayName;
            AddActivity(incident, actor, "incident.assigned", $"Assigned to {owner.DisplayName}.");
        }
        else
        {
            incident.OwnerId = null;
            incident.OwnerName = null;
            AddActivity(incident, actor, "incident.assigned", "Owner cleared.");
        }

        incident.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "incident.assign", "Incident", id.ToString(), "Succeeded", cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    private void LinkAlert(Incident incident, SecurityAlert alert)
    {
        incident.IncidentAlerts.Add(new IncidentAlert
        {
            IncidentId = incident.Id,
            AlertId = alert.Id,
            LinkedAtUtc = DateTime.UtcNow
        });
        if (AlertWorkflow.CanTransition(alert.Status, AlertWorkflowStatus.LinkedToIncident))
        {
            alert.Status = AlertWorkflowStatus.LinkedToIncident;
            alert.UpdatedAtUtc = DateTime.UtcNow;
        }

        if (alert.AssetId is { } assetId &&
            incident.IncidentAssets.All(x => x.AssetId != assetId))
        {
            incident.IncidentAssets.Add(new IncidentAsset
            {
                IncidentId = incident.Id,
                AssetId = assetId,
                LinkedAtUtc = DateTime.UtcNow
            });
        }
    }

    private static void AddActivity(Incident incident, ActorContext actor, string action, string details)
    {
        incident.Activity.Add(new IncidentActivity
        {
            IncidentId = incident.Id,
            ActorId = actor.UserId,
            ActorName = actor.DisplayName,
            Action = action,
            Details = details,
            CreatedAtUtc = DateTime.UtcNow
        });
    }

    private async Task<Incident> LoadAsync(
        ActorContext actor, Guid id, bool tracking, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        IQueryable<Incident> query = db.Incidents;
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        query = query
            .Include(i => i.IncidentAlerts).ThenInclude(x => x.Alert!).ThenInclude(a => a.Asset)
            .Include(i => i.IncidentAssets).ThenInclude(x => x.Asset)
            .Include(i => i.Activity);

        return await query.FirstOrDefaultAsync(
                   i => i.Id == id && i.EnvironmentId == environmentId, cancellationToken)
               ?? throw new NotFoundException("Incident not found.");
    }

    private static IncidentDetailDto ToDetail(Incident incident)
    {
        var alerts = incident.IncidentAlerts
            .Where(x => x.Alert != null)
            .Select(x => ServiceCommon.ToListItem(x.Alert!))
            .OrderByDescending(a => a.OccurredAtUtc)
            .ToList();
        var assets = incident.IncidentAssets
            .Where(x => x.Asset != null)
            .Select(x => new AssetDto(
                x.Asset!.Id, x.Asset.Name, x.Asset.Platform, x.Asset.Group,
                x.Asset.ConnectionState, x.Asset.LastSeenUtc, x.Asset.AgentVersion,
                0, x.Asset.Alerts.Count))
            .ToList();

        return new IncidentDetailDto(
            incident.Id, incident.Title, incident.Summary, incident.Severity, incident.Status,
            incident.OwnerId, incident.OwnerName, incident.CreatedAtUtc, incident.UpdatedAtUtc,
            incident.IncidentAlerts.Count, incident.IncidentAssets.Count,
            alerts, assets,
            incident.Activity.OrderBy(a => a.CreatedAtUtc)
                .Select(a => new IncidentActivityDto(a.Id, a.ActorName, a.Action, a.Details, a.CreatedAtUtc))
                .ToList());
    }
}
