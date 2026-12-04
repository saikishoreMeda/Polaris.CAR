using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Application.Interfaces;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars/{id:guid}/history")]
public sealed class CarHistoryController(IAuditService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CarHistoryResponse>>> List(Guid id, CancellationToken ct) =>
        Ok(await service.HistoryAsync(id, ct));
}
