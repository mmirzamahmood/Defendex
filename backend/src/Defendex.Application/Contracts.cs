using Defendex.Domain;

namespace Defendex.Application;

/// <summary>Authenticated actor passed from the API boundary into use-case services.</summary>
public sealed record ActorContext(
    Guid UserId,
    string DisplayName,
    IReadOnlyList<string> Roles,
    Guid? EnvironmentId,
    string? CorrelationId = null)
{
    public bool IsInRole(string role) => Roles.Contains(role);
    public bool IsAdministrator => IsInRole(DefendexRoles.Administrator);
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record CurrentUserDto(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

public sealed record AlertListItemDto(
    Guid Id,
    DateTime OccurredAtUtc,
    DateTime IngestedAtUtc,
    string Source,
    int? SourceSeverityLevel,
    DefendexPriority Priority,
    string RuleId,
    string RuleDescription,
    IReadOnlyList<string> RuleGroups,
    Guid? AssetId,
    string? AssetName,
    AlertWorkflowStatus Status,
    Guid? AssigneeId,
    string? AssigneeName,
    AlertDisposition? Disposition);

public sealed record AlertNoteDto(Guid Id, string AuthorName, string Body, DateTime CreatedAtUtc);

public sealed record AlertDetailDto(
    Guid Id,
    DateTime OccurredAtUtc,
    DateTime IngestedAtUtc,
    string Source,
    string? SourceAlertId,
    string? SourceReference,
    int? SourceSeverityLevel,
    DefendexPriority Priority,
    string RuleId,
    string RuleDescription,
    IReadOnlyList<string> RuleGroups,
    Guid? AssetId,
    string? AssetName,
    AlertWorkflowStatus Status,
    Guid? AssigneeId,
    string? AssigneeName,
    AlertDisposition? Disposition,
    IReadOnlyList<AlertNoteDto> Notes,
    IReadOnlyList<Guid> LinkedIncidentIds);

public sealed record AlertQuery(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    DefendexPriority? Priority = null,
    AlertWorkflowStatus? Status = null,
    Guid? AssetId = null,
    Guid? AssigneeId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null);

public sealed record IncidentListItemDto(
    Guid Id,
    string Title,
    string Summary,
    DefendexPriority Severity,
    IncidentStatus Status,
    Guid? OwnerId,
    string? OwnerName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    int AlertCount,
    int AssetCount);

public sealed record IncidentActivityDto(
    Guid Id, string ActorName, string Action, string Details, DateTime CreatedAtUtc);

public sealed record IncidentDetailDto(
    Guid Id,
    string Title,
    string Summary,
    DefendexPriority Severity,
    IncidentStatus Status,
    Guid? OwnerId,
    string? OwnerName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    int AlertCount,
    int AssetCount,
    IReadOnlyList<AlertListItemDto> Alerts,
    IReadOnlyList<AssetDto> Assets,
    IReadOnlyList<IncidentActivityDto> Activity);

public sealed record CreateIncidentRequest(
    string Title, string Summary, DefendexPriority Severity, IReadOnlyList<Guid>? AlertIds);

public sealed record AssetDto(
    Guid Id,
    string Name,
    string Platform,
    string Group,
    AgentConnectionState ConnectionState,
    DateTime? LastSeenUtc,
    string AgentVersion,
    int OpenAlertCount,
    int TotalAlertCount);

public sealed record AssetDetailDto(
    Guid Id,
    string Name,
    string Platform,
    string Group,
    AgentConnectionState ConnectionState,
    DateTime? LastSeenUtc,
    string AgentVersion,
    int OpenAlertCount,
    int TotalAlertCount,
    IReadOnlyList<AlertListItemDto> RecentAlerts);

public sealed record VulnerabilityDto(
    Guid Id,
    Guid AssetId,
    string AssetName,
    string PackageName,
    string InstalledVersion,
    string? FixedVersion,
    string? CveId,
    DefendexPriority Severity,
    VulnerabilityStatus Status,
    DateTime DetectedAtUtc,
    string? SourceReference);

public sealed record SeverityCountDto(DefendexPriority Priority, int Count);

public sealed record DashboardSummaryDto(
    int AlertsLast24h,
    int CriticalOpen,
    int HighOpen,
    int OpenIncidents,
    int AffectedAssets,
    int TotalAssets,
    int HealthyAssets,
    int StaleAssets,
    IntegrationHealth IntegrationHealth,
    DateTime? LastSyncUtc,
    IReadOnlyList<SeverityCountDto> SeverityDistribution,
    IReadOnlyList<AlertListItemDto> RecentAlerts,
    IReadOnlyList<IncidentListItemDto> RecentIncidents);

public sealed record AlertTrendPointDto(DateOnly Date, int Total, int Critical, int High);

public sealed record CountByKeyDto(string Key, int Count);

public sealed record AlertReportDto(
    int Total,
    IReadOnlyList<CountByKeyDto> ByPriority,
    IReadOnlyList<CountByKeyDto> ByStatus,
    IReadOnlyList<CountByKeyDto> ByAsset,
    IReadOnlyList<CountByKeyDto> ByRuleGroup);

/// <summary>Redacted export row: deliberately has no source reference or raw payload.</summary>
public sealed record AlertExportRow(
    DateTime OccurredAtUtc,
    string Source,
    int? SourceSeverityLevel,
    DefendexPriority Priority,
    string RuleId,
    string RuleDescription,
    string? AssetName,
    AlertWorkflowStatus Status,
    string? AssigneeName,
    AlertDisposition? Disposition);

public sealed record AuditEventDto(
    Guid Id,
    string ActorName,
    string Action,
    string TargetType,
    string? TargetId,
    string Outcome,
    DateTime CreatedAtUtc,
    string? CorrelationId);

public sealed record IntegrationDto(
    Guid Id, string Name, string Type, IntegrationHealth Health, DateTime? LastSyncUtc, string? LastError);

public sealed record IntegrationTestResultDto(IntegrationHealth Health, string Message, DateTime CheckedAtUtc);

public sealed record AdminUserDto(
    Guid Id, string Email, string DisplayName, bool IsActive, IReadOnlyList<string> Roles);

public sealed record AssignableUserDto(
    Guid Id, string DisplayName, string Email, IReadOnlyList<string> Roles);
