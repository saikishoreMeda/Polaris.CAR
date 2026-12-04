using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[ProducesResponseType<ProblemDetails>(501)]
public sealed class DashboardController : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<DashboardSummaryResponse>(200)]
    public ActionResult<DashboardSummaryResponse> Summary() =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);
}
