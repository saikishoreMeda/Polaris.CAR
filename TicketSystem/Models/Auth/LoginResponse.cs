namespace TicketSystem.Models.Auth;

/// <summary>A bearer token and its expiration time.</summary>
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);
