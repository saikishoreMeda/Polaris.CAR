using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Polaris.CAR.Application.DTOs;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("auth")]
[AllowAnonymous]
[ProducesResponseType<ProblemDetails>(501)]
public sealed class AuthController : ControllerBase
{
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(200)]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest request) =>
        Problem(title: "This operation is scheduled for Phase 2.", statusCode: 501);
}
