using System.Text.Json;

namespace TicketSystem.Models.Incidents;

/// <summary>A recorded incident change and its actor.</summary>
public sealed record IncidentAuditResponse(
    int Id,
    int IncidentId,
    string IncidentNumber,
    int ActorId,
    string ActorRole,
    string Action,
    DateTimeOffset CreatedAt,
    JsonElement Changes);
