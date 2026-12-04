using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars/{id:guid}")]
[ProducesResponseType<ProblemDetails>(501)]
public sealed class CarWorkflowController : ControllerBase
{
    [HttpPost("transitions")]
    [ProducesResponseType<CarResponse>(200)]
    public ActionResult<CarResponse> Transition(Guid id, [FromBody] CarTransitionRequest request) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpGet("allowed-transitions")]
    [ProducesResponseType<IReadOnlyList<AllowedTransitionResponse>>(200)]
    public ActionResult<IReadOnlyList<AllowedTransitionResponse>> Allowed(Guid id) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpPost("reassign")]
    [ProducesResponseType<CarResponse>(200)]
    public ActionResult<CarResponse> Reassign(Guid id, [FromBody] ReassignCarRequest request) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);
}
