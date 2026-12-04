namespace TicketSystem.Models.Auth;

public enum RegistrationStatus
{
    Created,
    EmailAlreadyExists,
    InvalidRole,
    RoleNotConfigured
}
