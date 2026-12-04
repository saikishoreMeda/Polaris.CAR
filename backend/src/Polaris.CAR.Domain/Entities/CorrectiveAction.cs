using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.Domain.Entities;

public sealed class CorrectiveAction
{
    public Guid Id { get; set; }
    public string CarNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CarSource Source { get; set; }
    public CarSeverity Severity { get; set; }
    public string Plant { get; set; } = string.Empty;
    public string? Line { get; set; }
    public string? PartNumber { get; set; }
    public CarStatus Status { get; set; }
    public string InitiatorId { get; set; } = string.Empty;
    public string? OwnerId { get; set; }
    public string? ApproverId { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? ContainmentAction { get; set; }
    public string? RootCause { get; set; }
    public string? CorrectiveActionPlan { get; set; }
    public string? VerificationNotes { get; set; }
    public string? CancellationComment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
