using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using TicketSystem.Data;
using TicketSystem.Models.Auth;
using TicketSystem.Options;

public sealed class LoginService(
    CarIncidentDbContext dbContext,
    IOptions<JwtOptions> jwtOptions,
    ILogger<LoginService> logger) : ILoginService
{
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword(
        "unused-dummy-password", workFactor: 12);

    public async Task<(RegistrationStatus Status, AccountResponse? Account)> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!RegistrationRoles.IsValid(request.Role))
        {
            return (RegistrationStatus.InvalidRole, null);
        }

        var roleIds = await dbContext.UserRoles
            .Where(role => role.RoleName == request.Role)
            .Select(role => role.Id)
            .Take(2)
            .ToListAsync(cancellationToken);
        if (roleIds.Count != 1)
        {
            logger.LogWarning("Registration role {Role} is missing or duplicated.", request.Role);
            return (RegistrationStatus.RoleNotConfigured, null);
        }

        var email = request.Email.Trim();
        if (await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return (RegistrationStatus.EmailAlreadyExists, null);
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            UserRoleId = roleIds[0],
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Users_Email"
            })
        {
            return (RegistrationStatus.EmailAlreadyExists, null);
        }

        return (RegistrationStatus.Created, new AccountResponse(user.Id, user.Name, user.Email));
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = await dbContext.Users.AsNoTracking()
            .Include(user => user.UserRole)
            .SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

        var validPassword = BCrypt.Net.BCrypt.Verify(request.Password, user?.Password ?? DummyHash);
        if (user is null || !validPassword)
        {
            return null;
        }

        var options = jwtOptions.Value;
        var expiresAt = DateTimeOffset.UtcNow.AddHours(1);
        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("role_name", user.UserRole.RoleName)
            ],
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public async Task<AccountResponse?> GetAccountAsync(int id, CancellationToken cancellationToken) =>
        await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => new AccountResponse(user.Id, user.Name, user.Email))
            .SingleOrDefaultAsync(cancellationToken);
}