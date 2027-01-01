using System.Security.Claims;
using Defendex.Application;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Defendex.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase(UserManager<ApplicationUser> userManager) : ControllerBase
{
    protected UserManager<ApplicationUser> UserManager => userManager;

    protected async Task<ActorContext> GetActorAsync()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? throw new UnauthorizedAccessException("Not authenticated.");
        var user = await userManager.FindByIdAsync(userIdValue)
                   ?? throw new UnauthorizedAccessException("Account no longer exists.");
        var roles = await userManager.GetRolesAsync(user);
        var correlationId = HttpContext.Items.TryGetValue("CorrelationId", out var value)
            ? value?.ToString()
            : HttpContext.TraceIdentifier;
        return new ActorContext(user.Id, user.DisplayName, roles.ToList(), user.EnvironmentId, correlationId);
    }
}
