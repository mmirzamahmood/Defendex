using System.Text;
using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Defendex.Api.Controllers;

public sealed record ExportRequest(DateTime? From, DateTime? To, DefendexPriority? Priority);
public sealed record UpdateUserRequest(bool IsActive, IReadOnlyList<string> Roles);

[Route("api/v1/reports")]
[Authorize]
public sealed class ReportsController(
    UserManager<ApplicationUser> userManager,
    IReportService reportService) : ApiControllerBase(userManager)
{
    [HttpGet("alerts")]
    public async Task<ActionResult<AlertReportDto>> Alerts(
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default) =>
        Ok(await reportService.GetAlertReportAsync(await GetActorAsync(), from, to, cancellationToken));

    [HttpPost("export")]
    [Authorize(Policy = "Export")]
    [EnableRateLimiting("export")]
    public async Task<IActionResult> Export(ExportRequest request, CancellationToken cancellationToken)
    {
        var rows = await reportService.ExportAlertsAsync(
            await GetActorAsync(), request.From, request.To, request.Priority, cancellationToken);
        var csv = CsvExport.BuildAlertCsv(rows);
        var fileName = $"defendex-alerts-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }
}

[Route("api/v1/audit-events")]
[Authorize(Policy = "AuditRead")]
public sealed class AuditController(
    UserManager<ApplicationUser> userManager,
    IAuditService auditService) : ApiControllerBase(userManager)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AuditEventDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? action = null,
        CancellationToken cancellationToken = default) =>
        Ok(await auditService.ListAsync(await GetActorAsync(), page, pageSize, action, cancellationToken));
}

[Route("api/v1/admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminController(
    UserManager<ApplicationUser> userManager,
    IAdminService adminService) : ApiControllerBase(userManager)
{
    [HttpGet("integrations")]
    public async Task<ActionResult<IReadOnlyList<IntegrationDto>>> Integrations(
        CancellationToken cancellationToken) =>
        Ok(await adminService.ListIntegrationsAsync(await GetActorAsync(), cancellationToken));

    [HttpPost("integrations/{id:guid}/test")]
    [EnableRateLimiting("integration-test")]
    public async Task<ActionResult<IntegrationTestResultDto>> TestIntegration(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await adminService.TestIntegrationAsync(await GetActorAsync(), id, cancellationToken));

    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<AdminUserDto>>> Users(
        CancellationToken cancellationToken) =>
        Ok(await adminService.ListUsersAsync(cancellationToken));

    [HttpPatch("users/{id:guid}")]
    public async Task<ActionResult<AdminUserDto>> UpdateUser(
        Guid id, UpdateUserRequest request, CancellationToken cancellationToken) =>
        Ok(await adminService.UpdateUserAsync(
            await GetActorAsync(), id, request.IsActive, request.Roles, cancellationToken));
}
