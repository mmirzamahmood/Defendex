using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Wazuh;

namespace Defendex.Domain.Tests;

public class WazuhResponseParserTests
{
    // Sanitized synthetic fixture shaped like a Wazuh Indexer search response.
    private const string IndexerJson = """
        {
          "hits": {
            "total": { "value": 1 },
            "hits": [
              {
                "_index": "wazuh-alerts-4.x-2027.01.01",
                "_id": "synthetic-doc-0001",
                "_source": {
                  "timestamp": "2027-01-01T10:15:00.000+0000",
                  "rule": {
                    "id": "5710",
                    "level": 10,
                    "description": "Synthetic: multiple failed login attempts",
                    "groups": ["authentication_failed", "synthetic"]
                  },
                  "agent": { "id": "001", "name": "LAB-ENDPOINT-01" }
                }
              }
            ]
          }
        }
        """;

    [Fact]
    public void ParsesIndexerAlertDocuments()
    {
        var alerts = WazuhResponseParser.ParseIndexerAlerts(IndexerJson);
        var alert = Assert.Single(alerts);
        Assert.Equal("Wazuh", alert.Source);
        Assert.Equal("synthetic-doc-0001", alert.SourceAlertId);
        Assert.Equal(10, alert.SourceSeverityLevel);
        Assert.Equal("5710", alert.RuleId);
        Assert.Contains("authentication_failed", alert.RuleGroups);
        Assert.Equal("LAB-ENDPOINT-01", alert.AssetName);
        Assert.Equal(
            new DateTime(2027, 1, 1, 10, 15, 0, DateTimeKind.Utc), alert.OccurredAtUtc);
    }

    [Fact]
    public void EmptyIndexerResponseYieldsNoAlerts() =>
        Assert.Empty(WazuhResponseParser.ParseIndexerAlerts("""{"hits":{"hits":[]}}"""));

    [Fact]
    public void ParsesManagerAgents()
    {
        const string managerJson = """
            {
              "data": {
                "affected_items": [
                  {
                    "id": "001",
                    "name": "LAB-ENDPOINT-01",
                    "status": "active",
                    "version": "Wazuh v4.9.0",
                    "group": ["workstations"],
                    "os": { "name": "Ubuntu", "version": "24.04" },
                    "lastKeepAlive": "2027-01-01T10:10:00+00:00"
                  }
                ]
              }
            }
            """;

        var agents = WazuhResponseParser.ParseManagerAgents(managerJson);
        var agent = Assert.Single(agents);
        Assert.Equal("001", agent.SourceAgentId);
        Assert.Equal(AgentConnectionState.Active, agent.ConnectionState);
        Assert.Equal("Ubuntu 24.04", agent.Platform);
        Assert.Equal("workstations", agent.Group);
    }
}

public class CsvExportTests
{
    [Fact]
    public void ExportIsRedactedAndEscaped()
    {
        var rows = new[]
        {
            new AlertExportRow(
                new DateTime(2027, 1, 1, 10, 15, 0, DateTimeKind.Utc),
                "Synthetic", 10, DefendexPriority.High, "5710",
                "=SUM(A1:A2), \"quoted\" description", "LAB-ENDPOINT-01",
                AlertWorkflowStatus.New, null, null)
        };

        var csv = CsvExport.BuildAlertCsv(rows);

        Assert.Contains("occurredAtUtc,source,sourceSeverityLevel,priority", csv);
        Assert.DoesNotContain("sourceReference", csv);
        Assert.DoesNotContain("synthetic-doc", csv);
        // Formula injection neutralised and quoting escaped.
        Assert.Contains("'=SUM(A1:A2), \"\"quoted\"\" description", csv);
    }
}
