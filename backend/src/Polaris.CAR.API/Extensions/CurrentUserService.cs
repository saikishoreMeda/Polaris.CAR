using System.Security.Claims;
using Polaris.CAR.Application.Interfaces;

namespace Polaris.CAR.API.Extensions;

internal sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
    public bool IsInRole(string role) => accessor.HttpContext?.User.IsInRole(role) == true;
}
