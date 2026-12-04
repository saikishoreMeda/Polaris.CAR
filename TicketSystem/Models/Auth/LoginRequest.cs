using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Models.Auth;

/// <summary>Credentials used to authenticate an account.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, PasswordLength]
    public required string Password { get; init; }
}
