using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Application.Interfaces;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars")]
public sealed class CarsController(ICarService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<CarListResponse>>> List([FromQuery] CarFilterRequest request, CancellationToken ct) =>
        await service.ListAsync(request, ct);

    [HttpPost]
    [ProducesResponseType<CarResponse>(201)]
    public async Task<ActionResult<CarResponse>> Create(CreateCarRequest request, CancellationToken ct)
    {
        var car = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = car.Id }, car);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CarResponse>> Get(Guid id, CancellationToken ct)
    {
        var car = await service.GetAsync(id, ct);
        return car is null ? NotFound() : Ok(car);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CarResponse>> Update(Guid id, UpdateCarRequest request, CancellationToken ct) =>
        await service.UpdateAsync(id, request, ct);

    [HttpGet("assignees")]
    public async Task<ActionResult<IReadOnlyList<CarUserOption>>> Assignees(
        [FromServices] ICarDirectoryService directory, CancellationToken ct) => Ok(await directory.ListUsersAsync(ct));
}
