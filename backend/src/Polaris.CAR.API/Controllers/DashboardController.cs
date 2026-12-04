using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Application.Interfaces;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
public sealed class DashboardController(IDashboardService service) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> Summary(CancellationToken ct) =>
        await service.SummaryAsync(ct);
}
