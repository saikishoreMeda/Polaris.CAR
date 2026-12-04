public class Incident: BaseModel
{
    public string? Number { get; private set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string? Severity { get; set; }
    public string? Plant { get; set; }
    public string? Line { get; set; }
    public string? PartNumber { get; set; }
    public int? InitiatorId { get; set; }
    public User? Initiator { get; set; }
    public int? OwnerId { get; set; }
    public User? Owner { get; set; }
    public int? ApproverId { get; set; }
    public User? Approver { get; set; }
    public DateTime? DueDate { get; set; }
    public string? ContainmentAction { get; set; }
    public string? RootCause { get; set; }
    public string? CorrectiveActionPlan { get; set; }
    public string? VerificationNotes { get; set; }
    public string? Status { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? CancellationComment { get; set; }
}