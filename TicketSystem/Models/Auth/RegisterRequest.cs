using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Models.Auth;

/// <summary>Details for registering a new account.</summary>
public sealed record RegisterRequest
{
    [Required, MaxLength(200)]
    public required string Name { get; init; }

    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MinLength(8, ErrorMessage = "Password must be at least 8 characters."), PasswordLength]
    public required string Password { get; init; }

    [Required]
    [AllowedValues(RegistrationRoles.Initiator, RegistrationRoles.Owner, RegistrationRoles.Approver,
        ErrorMessage = "Role must be Initiator, Owner, or Approver.")]
    public required string Role { get; init; }
}
