using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.Middleware;
using TicketSystem.Models.Auth;
using TicketSystem.Models.Incidents;
using TicketSystem.Services;

namespace TicketSystem.Controllers;

[ApiController]
[Authorize]
[Route("api/Incident")]
public sealed class IncidentController(IIncident incidentService) : ControllerBase
{
    private CurrentUser Actor => HttpContext.Items[typeof(CurrentUser)] as CurrentUser
        ?? throw new InvalidOperationException("Authenticated user context is unavailable.");

    [HttpGet]
    [EndpointSummary("List incidents")]
    [ProducesResponseType<IReadOnlyList<IncidentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IncidentResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await incidentService.GetAllIncidentsAsync(Actor, cancellationToken));

    [HttpGet("{id:int}")]
    [EndpointSummary("Get an incident")]
    [ProducesResponseType<IncidentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidentResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var incident = await incidentService.GetIncidentByIdAsync(id, cancellationToken);
        if (incident is null)
        {
            return NotFound();
        }

        var actor = Actor;
        if (actor.RoleName is not (RegistrationRoles.Owner or RegistrationRoles.Approver)
            && incident.InitiatorId != actor.Id)
        {
            return Forbid();
        }

        return Ok(incident);
    }

    [HttpPost]
    [EndpointSummary("Create an incident")]
    [ProducesResponseType<IncidentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IncidentResponse>> Create(
        IncidentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var incident = await incidentService.CreateIncidentAsync(request, Actor, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = incident.Id }, incident);
        }
        catch (IncidentAssignmentException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Owner or approver does not exist.");
        }
    }

    [HttpPut("{id:int}")]
    [EndpointSummary("Replace incident details")]
    [ProducesResponseType<IncidentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidentResponse>> Update(
        int id, IncidentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var incident = await incidentService.UpdateIncidentAsync(id, request, Actor, cancellationToken);
            return incident is null ? NotFound() : Ok(incident);
        }
        catch (IncidentAssignmentException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Owner or approver does not exist.");
        }
    }

    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete an incident")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var actor = Actor;
        if (actor.RoleName != RegistrationRoles.Owner)
        {
            return Forbid();
        }

        return await incidentService.DeleteIncidentAsync(id, actor, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpGet("{id:int}/audit")]
    [EndpointSummary("Get incident audit history, including deleted incidents")]
    [ProducesResponseType<IReadOnlyList<IncidentAuditResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IncidentAuditResponse>>> GetAudit(
        int id, CancellationToken cancellationToken) =>
        Ok(await incidentService.GetAuditAsync(id, cancellationToken));
}