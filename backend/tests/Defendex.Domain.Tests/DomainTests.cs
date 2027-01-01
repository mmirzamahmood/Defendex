using Defendex.Domain;

namespace Defendex.Domain.Tests;

public class PriorityMappingPolicyTests
{
    [Theory]
    [InlineData(15, DefendexPriority.Critical)]
    [InlineData(12, DefendexPriority.Critical)]
    [InlineData(11, DefendexPriority.High)]
    [InlineData(9, DefendexPriority.High)]
    [InlineData(8, DefendexPriority.Medium)]
    [InlineData(6, DefendexPriority.Medium)]
    [InlineData(5, DefendexPriority.Low)]
    [InlineData(3, DefendexPriority.Low)]
    [InlineData(2, DefendexPriority.Informational)]
    [InlineData(0, DefendexPriority.Informational)]
    [InlineData(16, DefendexPriority.Unclassified)]
    [InlineData(-1, DefendexPriority.Unclassified)]
    public void MapsWazuhRuleLevelBoundaries(int level, DefendexPriority expected) =>
        Assert.Equal(expected, PriorityMappingPolicy.MapWazuhRuleLevel(level));

    [Fact]
    public void MissingLevelIsUnclassified() =>
        Assert.Equal(DefendexPriority.Unclassified, PriorityMappingPolicy.MapWazuhRuleLevel(null));
}

public class IncidentWorkflowTests
{
    [Theory]
    [InlineData(IncidentStatus.New, IncidentStatus.Triage)]
    [InlineData(IncidentStatus.Triage, IncidentStatus.InProgress)]
    [InlineData(IncidentStatus.InProgress, IncidentStatus.Contained)]
    [InlineData(IncidentStatus.Contained, IncidentStatus.Resolved)]
    [InlineData(IncidentStatus.Resolved, IncidentStatus.Closed)]
    [InlineData(IncidentStatus.Closed, IncidentStatus.Reopened)]
    [InlineData(IncidentStatus.Reopened, IncidentStatus.InProgress)]
    public void AllowsValidTransitions(IncidentStatus from, IncidentStatus to) =>
        IncidentWorkflow.ValidateTransition(from, to, "documented reason");

    [Theory]
    [InlineData(IncidentStatus.New, IncidentStatus.Resolved)]
    [InlineData(IncidentStatus.New, IncidentStatus.Contained)]
    [InlineData(IncidentStatus.Closed, IncidentStatus.InProgress)]
    [InlineData(IncidentStatus.Resolved, IncidentStatus.Triage)]
    [InlineData(IncidentStatus.Triage, IncidentStatus.Triage)]
    public void RejectsInvalidTransitions(IncidentStatus from, IncidentStatus to) =>
        Assert.Throws<DomainRuleException>(
            () => IncidentWorkflow.ValidateTransition(from, to, "documented reason"));

    [Fact]
    public void ClosingRequiresReason() =>
        Assert.Throws<DomainRuleException>(
            () => IncidentWorkflow.ValidateTransition(
                IncidentStatus.Resolved, IncidentStatus.Closed, reason: null));

    [Fact]
    public void ReopeningRequiresReason() =>
        Assert.Throws<DomainRuleException>(
            () => IncidentWorkflow.ValidateTransition(
                IncidentStatus.Closed, IncidentStatus.Reopened, reason: "  "));
}

public class AlertFingerprintTests
{
    private static readonly DateTime Occurred = new(2027, 1, 1, 10, 15, 0, DateTimeKind.Utc);

    [Fact]
    public void SameSourceEventProducesSameFingerprint()
    {
        var first = AlertFingerprint.Compute("Wazuh", "doc-1", "5710", "001", Occurred);
        var second = AlertFingerprint.Compute("wazuh", "doc-1", "9999", "002", Occurred.AddHours(3));
        Assert.Equal(first, second);
    }

    [Fact]
    public void DifferentSourceEventsProduceDifferentFingerprints()
    {
        var first = AlertFingerprint.Compute("Wazuh", "doc-1", "5710", "001", Occurred);
        var second = AlertFingerprint.Compute("Wazuh", "doc-2", "5710", "001", Occurred);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void FallsBackToRuleAssetAndTimeWithoutSourceId()
    {
        var first = AlertFingerprint.Compute("Synthetic", null, "5710", "agent-1", Occurred);
        var second = AlertFingerprint.Compute("Synthetic", null, "5710", "agent-1", Occurred);
        var differentTime = AlertFingerprint.Compute(
            "Synthetic", null, "5710", "agent-1", Occurred.AddMinutes(1));
        Assert.Equal(first, second);
        Assert.NotEqual(first, differentTime);
    }
}
