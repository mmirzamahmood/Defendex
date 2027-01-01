using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Defendex.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Defendex.Infrastructure.Services;

public sealed class AdminService(
    DefendexDbContext db,
    UserManager<ApplicationUser> userManager,
    IWazuhIndexerClient indexerClient,
    IWazuhManagerClient managerClient,
    IOptions<WazuhOptions> wazuhOptions) : IAdminService
{
    public async Task<IReadOnlyList<IntegrationDto>> ListIntegrationsAsync(
        ActorContext actor, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var integrations = await db.Integrations.AsNoTracking()
            .Where(i => i.EnvironmentId == environmentId)
            .OrderBy(i => i.Name)
            .ToListAsync(cancellationToken);
        // Secrets are never part of this DTO.
        return integrations
            .Select(i => new IntegrationDto(i.Id, i.Name, i.Type, i.Health, i.LastSyncUtc, i.LastError))
            .ToList();
    }

    public async Task<IntegrationTestResultDto> TestIntegrationAsync(
        ActorContext actor, Guid id, CancellationToken cancellationToken)
    {
        var environmentId = ServiceCommon.RequireEnvironment(actor);
        var integration = await db.Integrations
            .FirstOrDefaultAsync(i => i.Id == id && i.EnvironmentId == environmentId, cancellationToken)
            ?? throw new NotFoundException("Integration not found.");

        IntegrationTestResultDto result;
        if (string.Equals(integration.Type, "Synthetic", StringComparison.OrdinalIgnoreCase))
        {
            integration.Health = IntegrationHealth.Connected;
            integration.LastError = null;
            result = new IntegrationTestResultDto(
                IntegrationHealth.Connected,
                "Synthetic demo adapter is available. No external system was contacted.",
                DateTime.UtcNow);
        }
        else if (!wazuhOptions.Value.Enabled)
        {
            integration.Health = IntegrationHealth.NotConfigured;
            result = new IntegrationTestResultDto(
                IntegrationHealth.NotConfigured,
                "Wazuh integration is disabled. Set Wazuh:Enabled=true and provide indexer/manager " +
                "credentials via environment variables or user-secrets, then test again.",
                DateTime.UtcNow);
        }
        else
        {
            try
            {
                var indexerOk = await indexerClient.TestConnectionAsync(cancellationToken);
                var managerOk = await managerClient.TestConnectionAsync(cancellationToken);
                integration.Health = indexerOk && managerOk
                    ? IntegrationHealth.Connected
                    : IntegrationHealth.Degraded;
                integration.LastError = integration.Health == IntegrationHealth.Connected
                    ? null
                    : "One or more Wazuh endpoints did not respond successfully.";
                result = new IntegrationTestResultDto(
                    integration.Health,
                    $"Indexer reachable: {indexerOk}. Manager API reachable: {managerOk}.",
                    DateTime.UtcNow);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                integration.Health = IntegrationHealth.Unavailable;
                integration.LastError = "Connection test failed; see application logs.";
                result = new IntegrationTestResultDto(
                    IntegrationHealth.Unavailable,
                    "Connection test failed. Check the configured URLs, credentials and network access.",
                    DateTime.UtcNow);
            }
        }

        integration.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await ServiceCommon.WriteAuditAsync(
            db, actor, "integration.test", "Integration", id.ToString(),
            result.Health.ToString(), cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<AdminUserDto>> ListUsersAsync(CancellationToken cancellationToken)
    {
        var users = await userManager.Users.AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync(cancellationToken);
        var result = new List<AdminUserDto>();
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            result.Add(new AdminUserDto(
                user.Id, user.Email ?? string.Empty, user.DisplayName, user.IsActive, roles.ToList()));
        }

        return result;
    }

    public async Task<AdminUserDto> UpdateUserAsync(
        ActorContext actor, Guid id, bool isActive, IReadOnlyList<string> roles,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString())
                   ?? throw new NotFoundException("User not found.");
        var requestedRoles = roles
            .Where(r => DefendexRoles.All.Contains(r))
            .Distinct()
            .ToList();
        if (requestedRoles.Count == 0)
        {
            throw new DomainRuleException("At least one valid role is required.");
        }

        user.IsActive = isActive;
        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            throw new DomainRuleException(
                string.Join(" ", update.Errors.Select(e => e.Description)));
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var toRemove = currentRoles.Except(requestedRoles).ToList();
        var toAdd = requestedRoles.Except(currentRoles).ToList();
        if (toRemove.Count > 0)
        {
            await userManager.RemoveFromRolesAsync(user, toRemove);
        }

        if (toAdd.Count > 0)
        {
            await userManager.AddToRolesAsync(user, toAdd);
        }

        await ServiceCommon.WriteAuditAsync(
            db, actor, "admin.user.update", "ApplicationUser", id.ToString(),
            "Succeeded", cancellationToken);
        var finalRoles = await userManager.GetRolesAsync(user);
        return new AdminUserDto(
            user.Id, user.Email ?? string.Empty, user.DisplayName, user.IsActive, finalRoles.ToList());
    }

    public async Task<IReadOnlyList<AssignableUserDto>> ListAssignableUsersAsync(
        CancellationToken cancellationToken)
    {
        var analysts = await userManager.GetUsersInRoleAsync(DefendexRoles.SecurityAnalyst);
        var leads = await userManager.GetUsersInRoleAsync(DefendexRoles.SecurityLead);
        var users = analysts.Concat(leads)
            .Where(u => u.IsActive)
            .GroupBy(u => u.Id)
            .Select(g => g.First())
            .OrderBy(u => u.DisplayName)
            .ToList();

        var result = new List<AssignableUserDto>();
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            result.Add(new AssignableUserDto(
                user.Id, user.DisplayName, user.Email ?? string.Empty, roles.ToList()));
        }

        return result;
    }
}
