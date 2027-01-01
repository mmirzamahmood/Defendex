namespace Defendex.Domain;

/// <summary>Logical lab / organisation scope. All telemetry is scoped to one environment.</summary>
public class Environment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AgentAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnvironmentId { get; set; }
    public Environment? Environment { get; set; }
    /// <summary>Upstream agent identifier (e.g. Wazuh agent id); synthetic in demo data.</summary>
    public string SourceAgentId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public AgentConnectionState ConnectionState { get; set; } = AgentConnectionState.Unknown;
    public DateTime? LastSeenUtc { get; set; }
    public string AgentVersion { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SecurityAlert> Alerts { get; set; } = [];
    public ICollection<VulnerabilityFinding> Vulnerabilities { get; set; } = [];
}

public class SecurityAlert
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnvironmentId { get; set; }
    public Environment? Environment { get; set; }
    public Guid? IntegrationId { get; set; }
    public Integration? Integration { get; set; }
    public Guid? AssetId { get; set; }
    public AgentAsset? Asset { get; set; }

    public string Source { get; set; } = string.Empty;
    public string? SourceAlertId { get; set; }
    /// <summary>Opaque reference back to the source record. Never exported.</summary>
    public string? SourceReference { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public DateTime IngestedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Source severity exactly as supplied (Wazuh rule level 0-15).</summary>
    public int? SourceSeverityLevel { get; set; }
    public DefendexPriority Priority { get; set; } = DefendexPriority.Unclassified;
    public string PriorityMappingVersion { get; set; } = PriorityMappingPolicy.CurrentVersion;

    public string RuleId { get; set; } = string.Empty;
    public string RuleDescription { get; set; } = string.Empty;
    /// <summary>Rule groups stored semicolon-separated; exposed as a list in DTOs.</summary>
    public string RuleGroupsCsv { get; set; } = string.Empty;

    public AlertWorkflowStatus Status { get; set; } = AlertWorkflowStatus.New;
    public Guid? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public AlertDisposition? Disposition { get; set; }
    public string DedupFingerprint { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<AlertNote> Notes { get; set; } = [];
    public ICollection<IncidentAlert> IncidentAlerts { get; set; } = [];

    public IReadOnlyList<string> RuleGroups =>
        string.IsNullOrWhiteSpace(RuleGroupsCsv)
            ? []
            : RuleGroupsCsv.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

public class AlertNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AlertId { get; set; }
    public SecurityAlert? Alert { get; set; }
    public Guid AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Incident
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnvironmentId { get; set; }
    public Environment? Environment { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DefendexPriority Severity { get; set; } = DefendexPriority.Medium;
    public IncidentStatus Status { get; set; } = IncidentStatus.New;
    public Guid? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
    public ICollection<IncidentAlert> IncidentAlerts { get; set; } = [];
    public ICollection<IncidentAsset> IncidentAssets { get; set; } = [];
    public ICollection<IncidentActivity> Activity { get; set; } = [];
}

public class IncidentAlert
{
    public Guid IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public Guid AlertId { get; set; }
    public SecurityAlert? Alert { get; set; }
    public DateTime LinkedAtUtc { get; set; } = DateTime.UtcNow;
}

public class IncidentAsset
{
    public Guid IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public Guid AssetId { get; set; }
    public AgentAsset? Asset { get; set; }
    public DateTime LinkedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Append-only incident history. Rows are never updated or deleted by the application.</summary>
public class IncidentActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class VulnerabilityFinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnvironmentId { get; set; }
    public Environment? Environment { get; set; }
    public Guid AssetId { get; set; }
    public AgentAsset? Asset { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string InstalledVersion { get; set; } = string.Empty;
    public string? FixedVersion { get; set; }
    public string? CveId { get; set; }
    public DefendexPriority Severity { get; set; } = DefendexPriority.Medium;
    public VulnerabilityStatus Status { get; set; } = VulnerabilityStatus.Open;
    public DateTime DetectedAtUtc { get; set; }
    public string? SourceReference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Integration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EnvironmentId { get; set; }
    public Environment? Environment { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Synthetic or Wazuh.</summary>
    public string Type { get; set; } = string.Empty;
    public IntegrationHealth Health { get; set; } = IntegrationHealth.NotConfigured;
    public DateTime? LastSyncUtc { get; set; }
    public string? LastError { get; set; }
    public string? Checkpoint { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SyncRun> SyncRuns { get; set; } = [];
}

public class SyncRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IntegrationId { get; set; }
    public Integration? Integration { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public SyncRunStatus Status { get; set; } = SyncRunStatus.Running;
    public int FetchedCount { get; set; }
    public int AcceptedCount { get; set; }
    public int DeduplicatedCount { get; set; }
    public int RejectedCount { get; set; }
    public string? Checkpoint { get; set; }
    /// <summary>Safe error summary only; never credentials or raw payloads.</summary>
    public string? ErrorSummary { get; set; }
}

/// <summary>Append-only audit record for sensitive actions (SDS 10.4).</summary>
public class AuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? EnvironmentId { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public string? TargetId { get; set; }
    public string Outcome { get; set; } = "Succeeded";
    public string? CorrelationId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipientId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
}
