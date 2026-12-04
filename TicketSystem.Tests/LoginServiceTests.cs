using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using TicketSystem.Data;
using TicketSystem.Models.Auth;
using TicketSystem.Options;

namespace TicketSystem.Tests;

public sealed class LoginServiceTests
{
    [Fact]
    public async Task RegistrationHashesPasswordAndLoginIssuesValidToken()
    {
        await using var db = CreateContext();
        db.UserRoles.Add(new UserRole { Id = 1, RoleName = RegistrationRoles.Initiator });
        await db.SaveChangesAsync();
        var jwt = CreateJwtOptions();
        var service = CreateService(db, jwt);
        var request = new RegisterRequest
        {
            Name = "Example User",
            Email = "user@example.test",
            Password = "example-password",
            Role = RegistrationRoles.Initiator
        };

        var (status, account) = await service.RegisterAsync(request, CancellationToken.None);

        Assert.Equal(RegistrationStatus.Created, status);
        Assert.NotNull(account);
        var user = await db.Users.SingleAsync();
        Assert.NotEqual(request.Password, user.Password);
        Assert.True(BCrypt.Net.BCrypt.Verify(request.Password, user.Password));
        Assert.Equal(1, user.UserRoleId);

        var login = await service.LoginAsync(new LoginRequest
        {
            Email = request.Email,
            Password = request.Password
        }, CancellationToken.None);
        Assert.NotNull(login);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(login.AccessToken, new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        }, out _);
        Assert.Equal(account.Id.ToString(), principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(RegistrationRoles.Initiator, principal.FindFirst("role_name")?.Value);
    }

    [Fact]
    public async Task InvalidCredentialsAndDuplicateEmailAreRejected()
    {
        await using var db = CreateContext();
        db.UserRoles.Add(new UserRole { Id = 1, RoleName = RegistrationRoles.Initiator });
        await db.SaveChangesAsync();
        var service = CreateService(db, CreateJwtOptions());
        var request = new RegisterRequest
        {
            Name = "Example User",
            Email = "user@example.test",
            Password = "example-password",
            Role = RegistrationRoles.Initiator
        };
        await service.RegisterAsync(request, CancellationToken.None);

        var (status, _) = await service.RegisterAsync(request, CancellationToken.None);
        Assert.Equal(RegistrationStatus.EmailAlreadyExists, status);
        Assert.Null(await service.LoginAsync(new LoginRequest
        {
            Email = request.Email,
            Password = "wrong-password"
        }, CancellationToken.None));
        Assert.Null(await service.LoginAsync(new LoginRequest
        {
            Email = "unknown@example.test",
            Password = request.Password
        }, CancellationToken.None));
    }

    [Fact]
    public async Task RegistrationRejectsUnsupportedMissingAndDuplicateRoles()
    {
        await using var db = CreateContext();
        var request = new RegisterRequest
        {
            Name = "Example User",
            Email = "user@example.test",
            Password = "example-password",
            Role = RegistrationRoles.Owner
        };

        var service = CreateService(db, CreateJwtOptions());
        var (invalid, _) = await service.RegisterAsync(request with { Role = "Administrator" }, CancellationToken.None);
        var (missing, _) = await service.RegisterAsync(request, CancellationToken.None);
        db.UserRoles.AddRange(
            new UserRole { Id = 1, RoleName = RegistrationRoles.Owner },
            new UserRole { Id = 2, RoleName = RegistrationRoles.Owner });
        await db.SaveChangesAsync();
        var (duplicated, _) = await service.RegisterAsync(request, CancellationToken.None);

        Assert.Equal(RegistrationStatus.InvalidRole, invalid);
        Assert.Equal(RegistrationStatus.RoleNotConfigured, missing);
        Assert.Equal(RegistrationStatus.RoleNotConfigured, duplicated);
        Assert.Empty(db.Users);
    }

    [Theory]
    [InlineData(RegistrationRoles.Initiator, 10)]
    [InlineData(RegistrationRoles.Owner, 20)]
    [InlineData(RegistrationRoles.Approver, 30)]
    public async Task RegistrationAssignsSelectedRole(string role, int roleId)
    {
        await using var db = CreateContext();
        db.UserRoles.AddRange(
            new UserRole { Id = 10, RoleName = RegistrationRoles.Initiator },
            new UserRole { Id = 20, RoleName = RegistrationRoles.Owner },
            new UserRole { Id = 30, RoleName = RegistrationRoles.Approver });
        await db.SaveChangesAsync();
        var service = CreateService(db, CreateJwtOptions());
        var request = new RegisterRequest
        {
            Name = "Example User",
            Email = "user@example.test",
            Password = "example-password",
            Role = role
        };

        var (status, _) = await service.RegisterAsync(request, CancellationToken.None);

        Assert.Equal(RegistrationStatus.Created, status);
        Assert.Equal(roleId, (await db.Users.SingleAsync()).UserRoleId);
    }

    [Fact]
    public void RegistrationReportsClearMinimumPasswordLength()
    {
        var request = new RegisterRequest
        {
            Name = "Example User",
            Email = "user@example.test",
            Password = "short",
            Role = RegistrationRoles.Initiator
        };
        var results = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request), results, true));
        Assert.Contains(results, result => result.ErrorMessage == "Password must be at least 8 characters.");
        var validRequest = request with { Password = "12345678" };
        Assert.True(Validator.TryValidateObject(validRequest, new ValidationContext(validRequest), [], true));
    }

    [Fact]
    public void PasswordLengthIsMeasuredInUtf8Bytes()
    {
        var attribute = new PasswordLengthAttribute();
        Assert.True(attribute.IsValid(new string('é', 36)));
        Assert.False(attribute.IsValid(new string('é', 37)));
    }

    private static CarIncidentDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CarIncidentDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static JwtOptions CreateJwtOptions() => new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = new string('x', 32)
    };

    private static LoginService CreateService(CarIncidentDbContext db, JwtOptions jwt) =>
        new(db, Microsoft.Extensions.Options.Options.Create(jwt),
            NullLogger<LoginService>.Instance);
}
