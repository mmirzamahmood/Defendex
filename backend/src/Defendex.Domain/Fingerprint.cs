using System.Security.Cryptography;
using System.Text;

namespace Defendex.Domain;

/// <summary>
/// Deterministic deduplication fingerprint for ingested alerts (SDS 7.3).
/// Stable for the same source event so reprocessing never duplicates.
/// </summary>
public static class AlertFingerprint
{
    public static string Compute(
        string source,
        string? sourceAlertId,
        string? ruleId,
        string? assetSourceId,
        DateTime occurredAtUtc)
    {
        var material = !string.IsNullOrWhiteSpace(sourceAlertId)
            ? $"{source.Trim().ToLowerInvariant()}|id|{sourceAlertId.Trim()}"
            : $"{source.Trim().ToLowerInvariant()}|{ruleId?.Trim()}|{assetSourceId?.Trim()}|{occurredAtUtc.ToUniversalTime():O}";

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(material));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
