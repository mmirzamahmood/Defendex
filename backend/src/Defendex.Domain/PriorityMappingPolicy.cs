namespace Defendex.Domain;

/// <summary>
/// Versioned mapping from a Wazuh rule level (0-15) to a Defendex triage
/// priority. The source severity is always preserved separately; this
/// priority is only a triage aid (SDS section 11.2).
/// </summary>
public static class PriorityMappingPolicy
{
    public const string CurrentVersion = "v1";

    public static DefendexPriority MapWazuhRuleLevel(int? ruleLevel) => ruleLevel switch
    {
        >= 12 and <= 15 => DefendexPriority.Critical,
        >= 9 and <= 11 => DefendexPriority.High,
        >= 6 and <= 8 => DefendexPriority.Medium,
        >= 3 and <= 5 => DefendexPriority.Low,
        >= 0 and <= 2 => DefendexPriority.Informational,
        _ => DefendexPriority.Unclassified
    };
}
