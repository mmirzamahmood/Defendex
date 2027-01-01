using Microsoft.AspNetCore.Identity;

namespace Defendex.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    /// <summary>Environment scope for telemetry access; null means no telemetry scope.</summary>
    public Guid? EnvironmentId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
