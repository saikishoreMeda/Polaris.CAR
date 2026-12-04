using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.Models.Auth;

namespace TicketSystem.Controllers;

[ApiController]
[Route("api/login")]
public sealed class LoginController(ILoginService loginService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AccountResponse>> Register(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var (status, account) = await loginService.RegisterAsync(request, cancellationToken);
        return status switch
        {
            RegistrationStatus.Created when account is not null =>
                CreatedAtAction(nameof(GetAccount), new { id = account.Id }, account),
            RegistrationStatus.EmailAlreadyExists =>
                Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is already registered."),
            RegistrationStatus.InvalidRole =>
                Problem(statusCode: StatusCodes.Status400BadRequest, title: "Role must be Initiator, Owner, or Approver."),
            RegistrationStatus.RoleNotConfigured =>
                Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Registration is unavailable."),
            _ => throw new InvalidOperationException("Unexpected registration result.")
        };
    }

    [HttpPost]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await loginService.LoginAsync(request, cancellationToken);
        if (response is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials.");
        }

        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        return Ok(response);
    }

    [Authorize]
    [HttpGet("users/{id:int}")]
    [ProducesResponseType<AccountResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountResponse>> GetAccount(int id, CancellationToken cancellationToken)
    {
        if (User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value != id.ToString())
        {
            return Forbid();
        }

        var account = await loginService.GetAccountAsync(id, cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }
}