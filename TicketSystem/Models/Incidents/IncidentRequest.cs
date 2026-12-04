using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Models.Incidents;

/// <summary>Incident details supplied when creating or replacing an incident.</summary>
public sealed record IncidentRequest
{
    [Required]
    public required string Title { get; init; }

    [Required]
    public required string Description { get; init; }

    public string? Source { get; init; }
    public string? Severity { get; init; }
    public string? Plant { get; init; }
    public string? Line { get; init; }
    public string? PartNumber { get; init; }

    [Range(1, int.MaxValue)]
    public int? OwnerId { get; init; }

    [Range(1, int.MaxValue)]
    public int? ApproverId { get; init; }

    public DateTimeOffset? DueDate { get; init; }
    public string? ContainmentAction { get; init; }
    public string? RootCause { get; init; }
    public string? CorrectiveActionPlan { get; init; }
    public string? VerificationNotes { get; init; }
    public string? Status { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }
    public string? CancellationComment { get; init; }
}
