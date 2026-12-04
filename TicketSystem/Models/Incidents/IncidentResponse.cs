namespace TicketSystem.Models.Incidents;

/// <summary>An incident and its assigned users.</summary>
public sealed record IncidentResponse(
    int Id,
    string Number,
    string Title,
    string Description,
    string? Source,
    string? Severity,
    string? Plant,
    string? Line,
    string? PartNumber,
    int? InitiatorId,
    int? OwnerId,
    int? ApproverId,
    DateTimeOffset? DueDate,
    string? ContainmentAction,
    string? RootCause,
    string? CorrectiveActionPlan,
    string? VerificationNotes,
    string? Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ClosedAt,
    string? CancellationComment);
