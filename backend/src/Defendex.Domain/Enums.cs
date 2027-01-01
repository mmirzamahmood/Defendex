namespace Defendex.Domain;

public enum DefendexPriority
{
    Critical,
    High,
    Medium,
    Low,
    Informational,
    Unclassified
}

public enum AlertWorkflowStatus
{
    New,
    Acknowledged,
    Assigned,
    Investigating,
    NeedsEscalation,
    LinkedToIncident,
    Resolved,
    Closed,
    ClosedAsDuplicate
}

public enum IncidentStatus
{
    New,
    Triage,
    InProgress,
    Contained,
    Resolved,
    Closed,
    Reopened
}

public enum AlertDisposition
{
    TruePositive,
    FalsePositive,
    NeedsReview,
    Benign
}

public enum IntegrationHealth
{
    Connected,
    Degraded,
    Unavailable,
    NotConfigured
}

public enum AgentConnectionState
{
    Active,
    Disconnected,
    NeverConnected,
    Unknown
}

public enum VulnerabilityStatus
{
    Open,
    InRemediation,
    Remediated,
    AcceptedRisk
}

public enum SyncRunStatus
{
    Running,
    Succeeded,
    PartiallySucceeded,
    Failed
}

public static class DefendexRoles
{
    public const string Administrator = "Administrator";
    public const string SecurityLead = "SecurityLead";
    public const string SecurityAnalyst = "SecurityAnalyst";
    public const string Auditor = "Auditor";
    public const string ManagementViewer = "ManagementViewer";

    public static readonly string[] All =
    [
        Administrator,
        SecurityLead,
        SecurityAnalyst,
        Auditor,
        ManagementViewer
    ];
}
