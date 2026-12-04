namespace TicketSystem.Models.Auth;

/// <summary>Public account information, without a password.</summary>
public sealed record AccountResponse(int Id, string Name, string Email);
