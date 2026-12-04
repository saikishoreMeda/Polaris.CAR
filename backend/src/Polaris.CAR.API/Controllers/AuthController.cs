using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Polaris.CAR.Application.DTOs;
using Polaris.CAR.Domain.Constants;
using Polaris.CAR.Infrastructure.Identity;

namespace Polaris.CAR.API.Controllers;

[ApiController]
[Route("auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IAntiforgery antiforgery)
    : ControllerBase
{
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult Csrf() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("sign-in")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var name = request.UsernameOrEmail.Trim();
        var account = await users.FindByNameAsync(name) ?? await users.FindByEmailAsync(name);
        if (account is null || !(await signIn.CheckPasswordSignInAsync(account, request.Password, lockoutOnFailure: true)).Succeeded)
            return Problem(title: "Invalid sign-in credentials.", statusCode: 401);
        var roles = await users.GetRolesAsync(account);
        if (!roles.Any(CarRoles.All.Contains))
            return Problem(title: "This account does not have a CAR role.", statusCode: 403);
        if (await users.GetTwoFactorEnabledAsync(account))
            return Problem(title: "This account requires a sign-in method that is not enabled for this application.", statusCode: 403);
        await signIn.SignInAsync(account, isPersistent: false);
        return new LoginResponse(account.Id, account.DisplayName, roles.ToArray());
    }

    [HttpGet("session")]
    public async Task<ActionResult<LoginResponse>> Session()
    {
        var account = await users.GetUserAsync(User);
        if (account is null) return Unauthorized();
        var roles = await users.GetRolesAsync(account);
        if (!roles.Any(CarRoles.All.Contains)) return Forbid();
        return new LoginResponse(account.Id, account.DisplayName, roles.ToArray());
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }
}
