using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars/{id:guid}/history")]
[ProducesResponseType<ProblemDetails>(501)]
public sealed class CarHistoryController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CarHistoryResponse>>(200)]
    public ActionResult<IReadOnlyList<CarHistoryResponse>> List(Guid id) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);
}
