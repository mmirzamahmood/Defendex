using System.Globalization;
using System.Text.Json;
using Defendex.Application;
using Defendex.Domain;

namespace Defendex.Infrastructure.Wazuh;

/// <summary>
/// Parses Wazuh Indexer search responses (wazuh-alerts-*) and manager API
/// agent responses into normalized records. Upstream text is treated as
/// untrusted data and is encoded by the UI layer before rendering.
/// </summary>
public static class WazuhResponseParser
{
    public static IReadOnlyList<NormalizedAlert> ParseIndexerAlerts(string json)
    {
        using var document = JsonDocument.Parse(json);
        var alerts = new List<NormalizedAlert>();

        if (!document.RootElement.TryGetProperty("hits", out var hits) ||
            !hits.TryGetProperty("hits", out var documents) ||
            documents.ValueKind != JsonValueKind.Array)
        {
            return alerts;
        }

        foreach (var hit in documents.EnumerateArray())
        {
            if (!hit.TryGetProperty("_source", out var source))
            {
                continue;
            }

            var documentId = GetString(hit, "_id");
            var rule = source.TryGetProperty("rule", out var ruleElement) ? ruleElement : default;
            var agent = source.TryGetProperty("agent", out var agentElement) ? agentElement : default;

            var groups = new List<string>();
            if (rule.ValueKind == JsonValueKind.Object &&
                rule.TryGetProperty("groups", out var groupElement) &&
                groupElement.ValueKind == JsonValueKind.Array)
            {
                groups.AddRange(groupElement.EnumerateArray()
                    .Where(g => g.ValueKind == JsonValueKind.String)
                    .Select(g => g.GetString()!));
            }

            alerts.Add(new NormalizedAlert(
                Source: "Wazuh",
                SourceAlertId: GetString(source, "id") ?? documentId,
                SourceReference: documentId,
                OccurredAtUtc: ParseTimestamp(GetString(source, "timestamp")) ?? DateTime.UtcNow,
                SourceSeverityLevel: GetInt(rule, "level"),
                RuleId: GetString(rule, "id") ?? string.Empty,
                RuleDescription: GetString(rule, "description") ?? string.Empty,
                RuleGroups: groups,
                AssetSourceId: GetString(agent, "id"),
                AssetName: GetString(agent, "name")));
        }

        return alerts;
    }

    public static IReadOnlyList<NormalizedAgent> ParseManagerAgents(string json)
    {
        using var document = JsonDocument.Parse(json);
        var agents = new List<NormalizedAgent>();

        if (!document.RootElement.TryGetProperty("data", out var data) ||
            !data.TryGetProperty("affected_items", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return agents;
        }

        foreach (var item in items.EnumerateArray())
        {
            var groups = new List<string>();
            if (item.TryGetProperty("group", out var groupElement) &&
                groupElement.ValueKind == JsonValueKind.Array)
            {
                groups.AddRange(groupElement.EnumerateArray()
                    .Where(g => g.ValueKind == JsonValueKind.String)
                    .Select(g => g.GetString()!));
            }

            agents.Add(new NormalizedAgent(
                SourceAgentId: GetString(item, "id") ?? string.Empty,
                Name: GetString(item, "name") ?? string.Empty,
                Platform: GetString(item, "os") is { } os ? os : ReadOsName(item),
                Group: groups.Count > 0 ? string.Join(", ", groups) : "default",
                ConnectionState: MapStatus(GetString(item, "status")),
                LastSeenUtc: ParseTimestamp(GetString(item, "lastKeepAlive")),
                AgentVersion: GetString(item, "version") ?? string.Empty));
        }

        return agents;
    }

    private static string ReadOsName(JsonElement item)
    {
        if (item.TryGetProperty("os", out var os) && os.ValueKind == JsonValueKind.Object)
        {
            var name = GetString(os, "name");
            var version = GetString(os, "version");
            return string.Join(" ", new[] { name, version }.Where(v => !string.IsNullOrWhiteSpace(v)));
        }

        return string.Empty;
    }

    private static AgentConnectionState MapStatus(string? status) => status?.ToLowerInvariant() switch
    {
        "active" => AgentConnectionState.Active,
        "disconnected" => AgentConnectionState.Disconnected,
        "never_connected" => AgentConnectionState.NeverConnected,
        _ => AgentConnectionState.Unknown
    };

    private static string? GetString(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(property, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }

    private static int? GetInt(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        return value.ValueKind == JsonValueKind.String &&
               int.TryParse(value.GetString(), out var parsed)
            ? parsed
            : null;
    }

    private static DateTime? ParseTimestamp(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParse(
            value, CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
            : null;
    }
}
