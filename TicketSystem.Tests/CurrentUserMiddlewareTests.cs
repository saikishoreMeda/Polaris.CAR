using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketSystem.Data;
using TicketSystem.Middleware;

namespace TicketSystem.Tests;

public sealed class CurrentUserMiddlewareTests
{
    [Fact]
    public async Task ReplacesTokenRoleWithCurrentDatabaseRole()
    {
        await using var db = CreateContext();
        db.UserRoles.Add(new UserRole { Id = 1, RoleName = "Owner" });
        db.Users.Add(new User { Id = 1, UserRoleId = 1 });
        await db.SaveChangesAsync();
        var context = CreateRequest("1");
        var called = false;
        var middleware = new CurrentUserMiddleware(_ => { called = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, db);

        Assert.True(called);
        Assert.Equal("Owner", context.User.FindFirst("role_name")?.Value);
        Assert.Equal(new CurrentUser(1, "Owner"), context.Items[typeof(CurrentUser)]);
    }

    [Theory]
    [InlineData("99")]
    [InlineData("invalid")]
    public async Task RejectsMissingUserOrInvalidSubject(string subject)
    {
        await using var db = CreateContext();
        using var services = CreateServices();
        var context = CreateRequest(subject);
        context.RequestServices = services;
        var called = false;
        var middleware = new CurrentUserMiddleware(_ => { called = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, db);

        Assert.False(called);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    private static CarIncidentDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CarIncidentDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static DefaultHttpContext CreateRequest(string subject) => new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", subject), new Claim("role_name", "Initiator")], "test"))
    };

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        return services.BuildServiceProvider();
    }
}
