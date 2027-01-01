using Defendex.Application;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Defendex.Api.Controllers;

public sealed record LoginRequest(string Email, string Password);

[Route("api/v1/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAuditService auditService) : ApiControllerBase(userManager)
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<CurrentUserDto>> Login(
        LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Email and password are required." });
        }

        var user = await UserManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            await auditService.RecordAsync(
                null, "auth.login.failed", "ApplicationUser", null, "Failed", cancellationToken);
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            var actor = new ActorContext(
                user.Id, user.DisplayName, [], user.EnvironmentId,
                HttpContext.Items["CorrelationId"]?.ToString());
            await auditService.RecordAsync(
                actor, "auth.login.failed", "ApplicationUser", user.Id.ToString(), "Failed",
                cancellationToken);
            return Unauthorized(new
            {
                message = result.IsLockedOut
                    ? "Account is temporarily locked. Try again later."
                    : "Invalid email or password."
            });
        }

        var roles = await UserManager.GetRolesAsync(user);
        var successActor = new ActorContext(
            user.Id, user.DisplayName, roles.ToList(), user.EnvironmentId,
            HttpContext.Items["CorrelationId"]?.ToString());
        await auditService.RecordAsync(
            successActor, "auth.login", "ApplicationUser", user.Id.ToString(), "Succeeded",
            cancellationToken);
        return Ok(new CurrentUserDto(user.Id, user.Email ?? string.Empty, user.DisplayName, roles.ToList()));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var actor = await GetActorAsync();
        await signInManager.SignOutAsync();
        await auditService.RecordAsync(
            actor, "auth.logout", "ApplicationUser", actor.UserId.ToString(), "Succeeded",
            cancellationToken);
        return NoContent();
    }
}

[Route("api/v1/users")]
[Authorize]
public sealed class UsersController(
    UserManager<ApplicationUser> userManager,
    IAdminService adminService) : ApiControllerBase(userManager)
{
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserDto>> Me()
    {
        var actor = await GetActorAsync();
        var user = await UserManager.FindByIdAsync(actor.UserId.ToString());
        return Ok(new CurrentUserDto(
            actor.UserId, user?.Email ?? string.Empty, actor.DisplayName, actor.Roles));
    }

    [HttpGet("assignable")]
    [Authorize(Policy = "AssignableRead")]
    public async Task<ActionResult<IReadOnlyList<AssignableUserDto>>> Assignable(
        CancellationToken cancellationToken) =>
        Ok(await adminService.ListAssignableUsersAsync(cancellationToken));
}
