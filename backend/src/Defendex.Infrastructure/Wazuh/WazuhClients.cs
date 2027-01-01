using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Defendex.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Defendex.Infrastructure.Wazuh;

/// <summary>
/// Wazuh Indexer (OpenSearch) client. Alert documents live in the
/// wazuh-alerts-* indices on the indexer, not in the manager API.
/// Credentials stay server-side; TLS certificate validation is never disabled.
/// </summary>
public sealed class WazuhIndexerClient(
    HttpClient httpClient,
    IOptions<WazuhOptions> options,
    ILogger<WazuhIndexerClient> logger) : IWazuhIndexerClient
{
    private readonly WazuhOptions _options = options.Value;

    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken)
    {
        EnsureConfigured();
        using var request = CreateRequest(HttpMethod.Get, "/_cluster/health");
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<IReadOnlyList<NormalizedAlert>> SearchAlertsAsync(
        DateTime fromUtc, int maxResults, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        var bounded = Math.Clamp(maxResults, 1, 1000);
        var body = new
        {
            size = bounded,
            sort = new[] { new Dictionary<string, string> { ["@timestamp"] = "asc" } },
            query = new
            {
                range = new Dictionary<string, object>
                {
                    ["timestamp"] = new { gte = fromUtc.ToUniversalTime().ToString("O") }
                }
            }
        };

        using var request = CreateRequest(HttpMethod.Post, "/wazuh-alerts-*/_search");
        request.Content = JsonContent.Create(body);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var alerts = WazuhResponseParser.ParseIndexerAlerts(json);
        logger.LogInformation("Wazuh indexer returned {Count} alert documents.", alerts.Count);
        return alerts;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, _options.IndexerUrl.TrimEnd('/') + path);
        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_options.IndexerUsername}:{_options.IndexerPassword}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        return request;
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.IndexerUrl) ||
            string.IsNullOrWhiteSpace(_options.IndexerUsername) ||
            string.IsNullOrWhiteSpace(_options.IndexerPassword))
        {
            throw new InvalidOperationException(
                "Wazuh indexer is not configured. Set Wazuh:IndexerUrl, Wazuh:IndexerUsername and " +
                "Wazuh:IndexerPassword via environment variables or user-secrets.");
        }
    }
}

/// <summary>
/// Wazuh manager API client for agent inventory and health. Uses the
/// manager's JWT authentication flow; credentials stay server-side.
/// </summary>
public sealed class WazuhManagerClient(
    HttpClient httpClient,
    IOptions<WazuhOptions> options,
    ILogger<WazuhManagerClient> logger) : IWazuhManagerClient
{
    private readonly WazuhOptions _options = options.Value;

    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken)
    {
        var token = await AuthenticateAsync(cancellationToken);
        return !string.IsNullOrWhiteSpace(token);
    }

    public async Task<IReadOnlyList<NormalizedAgent>> GetAgentsAsync(CancellationToken cancellationToken)
    {
        var token = await AuthenticateAsync(cancellationToken);
        using var request = new HttpRequestMessage(
            HttpMethod.Get, _options.ManagerUrl.TrimEnd('/') + "/agents?limit=500");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var agents = WazuhResponseParser.ParseManagerAgents(json);
        logger.LogInformation("Wazuh manager returned {Count} agents.", agents.Count);
        return agents;
    }

    private async Task<string> AuthenticateAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ManagerUrl) ||
            string.IsNullOrWhiteSpace(_options.ManagerUsername) ||
            string.IsNullOrWhiteSpace(_options.ManagerPassword))
        {
            throw new InvalidOperationException(
                "Wazuh manager API is not configured. Set Wazuh:ManagerUrl, Wazuh:ManagerUsername and " +
                "Wazuh:ManagerPassword via environment variables or user-secrets.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post, _options.ManagerUrl.TrimEnd('/') + "/security/user/authenticate");
        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_options.ManagerUsername}:{_options.ManagerPassword}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("data").GetProperty("token").GetString()
               ?? throw new InvalidOperationException("Wazuh manager authentication returned no token.");
    }
}
