using Defendex.Domain;

namespace Defendex.Application;

/// <summary>Thrown when a record does not exist or is outside the actor's scope.</summary>
public sealed class NotFoundException(string message) : Exception(message);

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(ActorContext actor, CancellationToken cancellationToken);
    Task<IReadOnlyList<AlertTrendPointDto>> GetAlertTrendsAsync(
        ActorContext actor, int days, CancellationToken cancellationToken);
}

public interface IAlertService
{
    Task<PagedResult<AlertListItemDto>> ListAsync(
        ActorContext actor, AlertQuery query, CancellationToken cancellationToken);
    Task<AlertDetailDto> GetAsync(ActorContext actor, Guid id, CancellationToken cancellationToken);
    Task<AlertDetailDto> AcknowledgeAsync(ActorContext actor, Guid id, CancellationToken cancellationToken);
    Task<AlertDetailDto> AssignAsync(
        ActorContext actor, Guid id, Guid? assigneeId, CancellationToken cancellationToken);
    Task<AlertDetailDto> AddNoteAsync(
        ActorContext actor, Guid id, string body, CancellationToken cancellationToken);
    Task<AlertDetailDto> SetDispositionAsync(
        ActorContext actor, Guid id, AlertDisposition disposition, CancellationToken cancellationToken);
}

public interface IIncidentService
{
    Task<PagedResult<IncidentListItemDto>> ListAsync(
        ActorContext actor, IncidentStatus? status, string? search, int page, int pageSize,
        CancellationToken cancellationToken);
    Task<IncidentDetailDto> GetAsync(ActorContext actor, Guid id, CancellationToken cancellationToken);
    Task<IncidentDetailDto> CreateAsync(
        ActorContext actor, CreateIncidentRequest request, CancellationToken cancellationToken);
    Task<IncidentDetailDto> LinkAlertAsync(
        ActorContext actor, Guid id, Guid alertId, CancellationToken cancellationToken);
    Task<IncidentDetailDto> TransitionAsync(
        ActorContext actor, Guid id, IncidentStatus status, string? reason,
        CancellationToken cancellationToken);
    Task<IncidentDetailDto> AddNoteAsync(
        ActorContext actor, Guid id, string body, CancellationToken cancellationToken);
    Task<IncidentDetailDto> AssignAsync(
        ActorContext actor, Guid id, Guid? ownerId, CancellationToken cancellationToken);
}

public interface IAssetService
{
    Task<IReadOnlyList<AssetDto>> ListAsync(ActorContext actor, CancellationToken cancellationToken);
    Task<AssetDetailDto> GetAsync(ActorContext actor, Guid id, CancellationToken cancellationToken);
}

public interface IVulnerabilityService
{
    Task<PagedResult<VulnerabilityDto>> ListAsync(
        ActorContext actor, DefendexPriority? severity, VulnerabilityStatus? status, Guid? assetId,
        string? search, int page, int pageSize, CancellationToken cancellationToken);
}

public interface IReportService
{
    Task<AlertReportDto> GetAlertReportAsync(
        ActorContext actor, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);
    Task<IReadOnlyList<AlertExportRow>> ExportAlertsAsync(
        ActorContext actor, DateTime? fromUtc, DateTime? toUtc, DefendexPriority? priority,
        CancellationToken cancellationToken);
}

public interface IAuditService
{
    Task<PagedResult<AuditEventDto>> ListAsync(
        ActorContext actor, int page, int pageSize, string? action, CancellationToken cancellationToken);
    Task RecordAsync(
        ActorContext? actor, string action, string targetType, string? targetId, string outcome,
        CancellationToken cancellationToken);
}

public interface IAdminService
{
    Task<IReadOnlyList<IntegrationDto>> ListIntegrationsAsync(
        ActorContext actor, CancellationToken cancellationToken);
    Task<IntegrationTestResultDto> TestIntegrationAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminUserDto>> ListUsersAsync(CancellationToken cancellationToken);
    Task<AdminUserDto> UpdateUserAsync(
        ActorContext actor, Guid id, bool isActive, IReadOnlyList<string> roles,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<AssignableUserDto>> ListAssignableUsersAsync(CancellationToken cancellationToken);
}
