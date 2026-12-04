using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Application.Interfaces;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars/{id:guid}")]
public sealed class CarWorkflowController(ICarWorkflowService service) : ControllerBase
{
    [HttpPost("transitions")]
    public async Task<ActionResult<CarResponse>> Transition(Guid id, CarTransitionRequest request, CancellationToken ct) =>
        await service.TransitionAsync(id, request, ct);

    [HttpGet("allowed-transitions")]
    public async Task<ActionResult<IReadOnlyList<AllowedTransitionResponse>>> Allowed(Guid id, CancellationToken ct) =>
        Ok(await service.AllowedAsync(id, ct));

    [HttpPost("reassign")]
    public async Task<ActionResult<CarResponse>> Reassign(Guid id, ReassignCarRequest request, CancellationToken ct) =>
        await service.ReassignAsync(id, request, ct);
}
