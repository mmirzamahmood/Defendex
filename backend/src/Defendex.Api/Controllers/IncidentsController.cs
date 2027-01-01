using Defendex.Application;
using Defendex.Domain;
using Defendex.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Defendex.Api.Controllers;

public sealed record LinkAlertRequest(Guid AlertId);
public sealed record TransitionRequest(IncidentStatus Status, string? Reason);
public sealed record IncidentAssignmentRequest(Guid? OwnerId);

[Route("api/v1/incidents")]
[Authorize(Policy = "AlertRead")]
public sealed class IncidentsController(
    UserManager<ApplicationUser> userManager,
    IIncidentService incidentService) : ApiControllerBase(userManager)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<IncidentListItemDto>>> List(
        [FromQuery] IncidentStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await incidentService.ListAsync(
            await GetActorAsync(), status, search, page, pageSize, cancellationToken));

    [HttpPost]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<IncidentDetailDto>> Create(
        CreateIncidentRequest request, CancellationToken cancellationToken)
    {
        var created = await incidentService.CreateAsync(
            await GetActorAsync(), request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<IncidentDetailDto>> Get(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await incidentService.GetAsync(await GetActorAsync(), id, cancellationToken));

    [HttpPost("{id:guid}/alerts")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<IncidentDetailDto>> LinkAlert(
        Guid id, LinkAlertRequest request, CancellationToken cancellationToken) =>
        Ok(await incidentService.LinkAlertAsync(
            await GetActorAsync(), id, request.AlertId, cancellationToken));

    [HttpPost("{id:guid}/transition")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<IncidentDetailDto>> Transition(
        Guid id, TransitionRequest request, CancellationToken cancellationToken) =>
        Ok(await incidentService.TransitionAsync(
            await GetActorAsync(), id, request.Status, request.Reason, cancellationToken));

    [HttpPost("{id:guid}/notes")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<IncidentDetailDto>> AddNote(
        Guid id, NoteRequest request, CancellationToken cancellationToken) =>
        Ok(await incidentService.AddNoteAsync(await GetActorAsync(), id, request.Body, cancellationToken));

    [HttpPatch("{id:guid}/assignment")]
    [Authorize(Policy = "Triage")]
    public async Task<ActionResult<IncidentDetailDto>> Assign(
        Guid id, IncidentAssignmentRequest request, CancellationToken cancellationToken) =>
        Ok(await incidentService.AssignAsync(
            await GetActorAsync(), id, request.OwnerId, cancellationToken));
}
