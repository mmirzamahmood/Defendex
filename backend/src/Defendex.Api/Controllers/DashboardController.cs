using Defendex.Application;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Defendex.Api.Controllers;

[Route("api/v1/dashboard")]
[Authorize]
public sealed class DashboardController(
    UserManager<ApplicationUser> userManager,
    IDashboardService dashboardService) : ApiControllerBase(userManager)
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetSummaryAsync(await GetActorAsync(), cancellationToken));

    [HttpGet("alert-trends")]
    public async Task<ActionResult<IReadOnlyList<AlertTrendPointDto>>> AlertTrends(
        [FromQuery] int days = 14, CancellationToken cancellationToken = default) =>
        Ok(await dashboardService.GetAlertTrendsAsync(await GetActorAsync(), days, cancellationToken));
}
