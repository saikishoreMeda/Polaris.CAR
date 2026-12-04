namespace TicketSystem.Models.Auth;

public static class RegistrationRoles
{
    public const string Initiator = "Initiator";
    public const string Owner = "Owner";
    public const string Approver = "Approver";

    public static bool IsValid(string? role) => role is Initiator or Owner or Approver;
}
