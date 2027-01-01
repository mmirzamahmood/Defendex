using System.Text;

namespace Defendex.Application;

/// <summary>
/// Builds the redacted alert CSV export. Source references and raw payloads
/// are never included (SDS success criterion SC-07).
/// </summary>
public static class CsvExport
{
    public static string BuildAlertCsv(IEnumerable<AlertExportRow> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "occurredAtUtc,source,sourceSeverityLevel,priority,ruleId,ruleDescription,assetName,status,assigneeName,disposition");

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(",", new[]
            {
                Escape(row.OccurredAtUtc.ToUniversalTime().ToString("O")),
                Escape(row.Source),
                Escape(row.SourceSeverityLevel?.ToString()),
                Escape(row.Priority.ToString()),
                Escape(row.RuleId),
                Escape(row.RuleDescription),
                Escape(row.AssetName),
                Escape(row.Status.ToString()),
                Escape(row.AssigneeName),
                Escape(row.Disposition?.ToString())
            }));
        }

        return builder.ToString();
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Neutralise spreadsheet formula injection from untrusted upstream text.
        var safe = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r'
            ? "'" + value
            : value;

        return safe.Contains(',') || safe.Contains('"') || safe.Contains('\n')
            ? "\"" + safe.Replace("\"", "\"\"") + "\""
            : safe;
    }
}
