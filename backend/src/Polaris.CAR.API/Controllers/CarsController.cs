using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("api/v1/cars")]
[ProducesResponseType<ProblemDetails>(501)]
public sealed class CarsController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResponse<CarListResponse>>(200)]
    public ActionResult<PagedResponse<CarListResponse>> List([FromQuery] CarFilterRequest request) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpPost]
    [ProducesResponseType<CarResponse>(201)]
    public ActionResult<CarResponse> Create([FromBody] CreateCarRequest request) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CarResponse>(200)]
    public ActionResult<CarResponse> Get(Guid id) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);

    [HttpPut("{id:guid}")]
    [ProducesResponseType<CarResponse>(200)]
    public ActionResult<CarResponse> Update(Guid id, [FromBody] UpdateCarRequest request) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);
}
