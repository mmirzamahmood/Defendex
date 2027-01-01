namespace Defendex.Domain;

public sealed class DomainRuleException(string message) : Exception(message);

/// <summary>Validated incident lifecycle transitions (SDS section 4.6, Appendix B).</summary>
public static class IncidentWorkflow
{
    private static readonly Dictionary<IncidentStatus, IncidentStatus[]> Allowed = new()
    {
        [IncidentStatus.New] = [IncidentStatus.Triage, IncidentStatus.InProgress, IncidentStatus.Closed],
        [IncidentStatus.Triage] = [IncidentStatus.InProgress, IncidentStatus.Contained, IncidentStatus.Closed],
        [IncidentStatus.InProgress] = [IncidentStatus.Contained, IncidentStatus.Resolved, IncidentStatus.Triage],
        [IncidentStatus.Contained] = [IncidentStatus.InProgress, IncidentStatus.Resolved],
        [IncidentStatus.Resolved] = [IncidentStatus.Closed, IncidentStatus.Reopened],
        [IncidentStatus.Closed] = [IncidentStatus.Reopened],
        [IncidentStatus.Reopened] = [IncidentStatus.Triage, IncidentStatus.InProgress, IncidentStatus.Contained, IncidentStatus.Closed]
    };

    public static bool CanTransition(IncidentStatus from, IncidentStatus to) =>
        from != to && Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static bool RequiresReason(IncidentStatus to) =>
        to is IncidentStatus.Closed or IncidentStatus.Reopened;

    public static void ValidateTransition(IncidentStatus from, IncidentStatus to, string? reason)
    {
        if (!CanTransition(from, to))
        {
            throw new DomainRuleException($"Incident cannot move from {from} to {to}.");
        }

        if (RequiresReason(to) && string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainRuleException($"A reason is required to move an incident to {to}.");
        }
    }
}

/// <summary>Validated alert workflow transitions (SDS Appendix A).</summary>
public static class AlertWorkflow
{
    private static readonly Dictionary<AlertWorkflowStatus, AlertWorkflowStatus[]> Allowed = new()
    {
        [AlertWorkflowStatus.New] =
        [
            AlertWorkflowStatus.Acknowledged, AlertWorkflowStatus.Assigned,
            AlertWorkflowStatus.LinkedToIncident, AlertWorkflowStatus.ClosedAsDuplicate
        ],
        [AlertWorkflowStatus.Acknowledged] =
        [
            AlertWorkflowStatus.Assigned, AlertWorkflowStatus.Investigating,
            AlertWorkflowStatus.LinkedToIncident, AlertWorkflowStatus.Resolved
        ],
        [AlertWorkflowStatus.Assigned] =
        [
            AlertWorkflowStatus.Investigating, AlertWorkflowStatus.NeedsEscalation,
            AlertWorkflowStatus.LinkedToIncident, AlertWorkflowStatus.ClosedAsDuplicate
        ],
        [AlertWorkflowStatus.Investigating] =
        [
            AlertWorkflowStatus.NeedsEscalation, AlertWorkflowStatus.LinkedToIncident,
            AlertWorkflowStatus.Resolved, AlertWorkflowStatus.Assigned
        ],
        [AlertWorkflowStatus.NeedsEscalation] =
        [
            AlertWorkflowStatus.Assigned, AlertWorkflowStatus.Investigating,
            AlertWorkflowStatus.LinkedToIncident, AlertWorkflowStatus.Resolved
        ],
        [AlertWorkflowStatus.LinkedToIncident] =
        [
            AlertWorkflowStatus.Investigating, AlertWorkflowStatus.Resolved
        ],
        [AlertWorkflowStatus.Resolved] =
        [
            AlertWorkflowStatus.Closed, AlertWorkflowStatus.Investigating
        ],
        [AlertWorkflowStatus.Closed] = [AlertWorkflowStatus.Investigating],
        [AlertWorkflowStatus.ClosedAsDuplicate] = [AlertWorkflowStatus.Investigating]
    };

    public static bool CanTransition(AlertWorkflowStatus from, AlertWorkflowStatus to) =>
        from == to || (Allowed.TryGetValue(from, out var next) && next.Contains(to));
}
