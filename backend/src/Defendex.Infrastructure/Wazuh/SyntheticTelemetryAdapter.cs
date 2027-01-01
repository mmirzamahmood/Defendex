using Defendex.Application;
using Defendex.Domain;

namespace Defendex.Infrastructure.Wazuh;

/// <summary>
/// Deterministic synthetic telemetry for demo mode. Every record is
/// invented (LAB-ENDPOINT-*, synthetic rule ids); no real telemetry is used.
/// </summary>
public sealed class SyntheticTelemetryAdapter : ISyntheticTelemetryAdapter
{
    private static readonly (string RuleId, string Description, string[] Groups, int MinLevel, int MaxLevel)[] Rules =
    [
        ("5710", "Synthetic: multiple failed login attempts", ["authentication_failed", "synthetic"], 8, 12),
        ("5501", "Synthetic: successful login outside expected hours", ["authentication_success", "synthetic"], 5, 8),
        ("60106", "Synthetic: new local user account created", ["account_management", "synthetic"], 9, 13),
        ("80710", "Synthetic: suspicious process execution pattern", ["process", "synthetic"], 10, 14),
        ("554", "Synthetic: monitored file integrity change", ["fim", "synthetic"], 6, 10),
        ("31151", "Synthetic: web request matched probe pattern", ["web", "synthetic"], 4, 9),
        ("1002", "Synthetic: unknown problem somewhere in the system", ["syslog", "synthetic"], 1, 4),
        ("502", "Synthetic: agent heartbeat delayed", ["agent", "synthetic"], 2, 5),
        ("91531", "Synthetic: privilege escalation attempt pattern", ["privilege_escalation", "synthetic"], 11, 15),
        ("5902", "Synthetic: user account password changed", ["account_management", "synthetic"], 3, 6)
    ];

    private static readonly string[] Platforms =
        ["Windows 11 Pro", "Ubuntu 24.04 LTS", "Windows Server 2022", "Debian 12", "macOS 14"];

    private static readonly string[] Groups = ["workstations", "servers", "lab"];

    public IReadOnlyList<NormalizedAgent> GenerateAgents(DateTime nowUtc, int count)
    {
        var random = new Random(42);
        var agents = new List<NormalizedAgent>();
        for (var i = 1; i <= count; i++)
        {
            var state = i % 6 == 0
                ? AgentConnectionState.Disconnected
                : AgentConnectionState.Active;
            agents.Add(new NormalizedAgent(
                SourceAgentId: $"synthetic-agent-{i:000}",
                Name: $"LAB-ENDPOINT-{i:00}",
                Platform: Platforms[(i - 1) % Platforms.Length],
                Group: Groups[(i - 1) % Groups.Length],
                ConnectionState: state,
                LastSeenUtc: state == AgentConnectionState.Active
                    ? nowUtc.AddMinutes(-random.Next(1, 30))
                    : nowUtc.AddHours(-random.Next(5, 72)),
                AgentVersion: "4.9.0 (synthetic)"));
        }

        return agents;
    }

    public IReadOnlyList<NormalizedAlert> GenerateAlerts(DateTime nowUtc, int count)
    {
        var random = new Random(1337);
        var alerts = new List<NormalizedAlert>();
        for (var i = 0; i < count; i++)
        {
            var rule = Rules[random.Next(Rules.Length)];
            var assetNumber = random.Next(1, 13);
            var occurred = nowUtc
                .AddDays(-random.Next(0, 14))
                .AddHours(-random.Next(0, 24))
                .AddMinutes(-random.Next(0, 60));
            if (occurred > nowUtc)
            {
                occurred = nowUtc.AddMinutes(-random.Next(1, 120));
            }

            alerts.Add(new NormalizedAlert(
                Source: "Synthetic",
                SourceAlertId: $"synthetic-alert-{i + 1:0000}",
                SourceReference: $"synthetic-doc-{i + 1:0000}",
                OccurredAtUtc: DateTime.SpecifyKind(occurred, DateTimeKind.Utc),
                SourceSeverityLevel: random.Next(rule.MinLevel, rule.MaxLevel + 1),
                RuleId: rule.RuleId,
                RuleDescription: rule.Description,
                RuleGroups: rule.Groups,
                AssetSourceId: $"synthetic-agent-{assetNumber:000}",
                AssetName: $"LAB-ENDPOINT-{assetNumber:00}"));
        }

        return alerts.OrderBy(a => a.OccurredAtUtc).ToList();
    }
}
