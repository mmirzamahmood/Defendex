using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Defendex.Api.Controllers;

[Route("api/v1/assets")]
[Authorize(Policy = "AlertRead")]
public sealed class AssetsController(
    UserManager<ApplicationUser> userManager,
    IAssetService assetService) : ApiControllerBase(userManager)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> List(CancellationToken cancellationToken) =>
        Ok(await assetService.ListAsync(await GetActorAsync(), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AssetDetailDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await assetService.GetAsync(await GetActorAsync(), id, cancellationToken));
}

[Route("api/v1/vulnerabilities")]
[Authorize(Policy = "AlertRead")]
public sealed class VulnerabilitiesController(
    UserManager<ApplicationUser> userManager,
    IVulnerabilityService vulnerabilityService) : ApiControllerBase(userManager)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<VulnerabilityDto>>> List(
        [FromQuery] DefendexPriority? severity = null,
        [FromQuery] VulnerabilityStatus? status = null,
        [FromQuery] Guid? assetId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await vulnerabilityService.ListAsync(
            await GetActorAsync(), severity, status, assetId, search, page, pageSize,
            cancellationToken));
}
