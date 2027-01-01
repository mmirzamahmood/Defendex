using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Defendex.Api.Controllers;

public sealed record AssignmentRequest(Guid? AssigneeId);
public sealed record NoteRequest(string Body);
public sealed record DispositionRequest(AlertDisposition Disposition);

[Route("api/v1/alerts")]
[Authorize(Policy = "AlertRead")]
public sealed class AlertsController(
    UserManager<ApplicationUser> userManager,
    IAlertService alertService) : ApiControllerBase(userManager)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AlertListItemDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] DefendexPriority? priority = null,
        [FromQuery] AlertWorkflowStatus? status = null,
        [FromQuery] Guid? assetId = null,
        [FromQuery] Guid? assigneeId = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = new AlertQuery(page, pageSize, search, priority, status, assetId, assigneeId, from, to);
        return Ok(await alertService.ListAsync(await GetActorAsync(), query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AlertDetailDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await alertService.GetAsync(await GetActorAsync(), id, cancellationToken));

    [HttpPost("{id:guid}/acknowledge")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<AlertDetailDto>> Acknowledge(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await alertService.AcknowledgeAsync(await GetActorAsync(), id, cancellationToken));

    [HttpPatch("{id:guid}/assignment")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<AlertDetailDto>> Assign(
        Guid id, AssignmentRequest request, CancellationToken cancellationToken) =>
        Ok(await alertService.AssignAsync(
            await GetActorAsync(), id, request.AssigneeId, cancellationToken));

    [HttpPost("{id:guid}/notes")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<AlertDetailDto>> AddNote(
        Guid id, NoteRequest request, CancellationToken cancellationToken) =>
        Ok(await alertService.AddNoteAsync(await GetActorAsync(), id, request.Body, cancellationToken));

    [HttpPost("{id:guid}/disposition")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<AlertDetailDto>> SetDisposition(
        Guid id, DispositionRequest request, CancellationToken cancellationToken) =>
        Ok(await alertService.SetDispositionAsync(
            await GetActorAsync(), id, request.Disposition, cancellationToken));
}
