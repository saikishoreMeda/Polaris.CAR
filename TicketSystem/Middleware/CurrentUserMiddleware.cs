using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using TicketSystem.Data;

namespace TicketSystem.Middleware;

public sealed class CurrentUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CarIncidentDbContext dbContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            if (!int.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
                || userId <= 0)
            {
                await context.ChallengeAsync();
                return;
            }

            var user = await dbContext.Users.AsNoTracking()
                .Where(item => item.Id == userId)
                .Select(item => new CurrentUser(item.Id, item.UserRole.RoleName))
                .SingleOrDefaultAsync(context.RequestAborted);

            if (user is null || string.IsNullOrWhiteSpace(user.RoleName))
            {
                await context.ChallengeAsync();
                return;
            }

            if (context.User.Identity is not ClaimsIdentity identity)
            {
                throw new InvalidOperationException("The authenticated identity must support claims.");
            }

            foreach (var claim in identity.FindAll("role_name").ToArray())
            {
                identity.RemoveClaim(claim);
            }
            identity.AddClaim(new Claim("role_name", user.RoleName));
            context.Items[typeof(CurrentUser)] = user;
        }

        await next(context);
    }
}
