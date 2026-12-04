using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.Domain.BusinessRules;

public enum WorkflowActor { Initiator, AssignedOwner, Approver }
public sealed record WorkflowStep(CarStatus From, CarStatus To, WorkflowActor Actor, string Label, bool RequiresComment = false);

public static class CarWorkflow
{
    private static readonly WorkflowStep[] Steps =
    [
        new(CarStatus.Draft, CarStatus.Open, WorkflowActor.Initiator, "Open CAR"),
        new(CarStatus.Open, CarStatus.Containment, WorkflowActor.AssignedOwner, "Start containment"),
        new(CarStatus.Containment, CarStatus.RootCauseAnalysis, WorkflowActor.AssignedOwner, "Record containment"),
        new(CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction, WorkflowActor.AssignedOwner, "Record root cause"),
        new(CarStatus.CorrectiveAction, CarStatus.Verification, WorkflowActor.AssignedOwner, "Send for verification"),
        new(CarStatus.Verification, CarStatus.Closed, WorkflowActor.Approver, "Close CAR"),
        new(CarStatus.Verification, CarStatus.CorrectiveAction, WorkflowActor.Approver, "Reject CAR", true)
    ];

    public static bool IsTerminal(CarStatus status) => status is CarStatus.Closed or CarStatus.Cancelled;

    public static IEnumerable<WorkflowStep> From(CarStatus status)
    {
        foreach (var step in Steps.Where(step => step.From == status))
            yield return step;
        if (!IsTerminal(status))
            yield return new(status, CarStatus.Cancelled, WorkflowActor.Approver, "Cancel CAR", true);
    }

    public static string? Validate(CorrectiveAction car, WorkflowStep step, DateOnly today, string? comment)
    {
        if (step.RequiresComment && string.IsNullOrWhiteSpace(comment))
            return "A comment is required for this transition.";

        return (step.From, step.To) switch
        {
            (CarStatus.Draft, CarStatus.Open) when string.IsNullOrWhiteSpace(car.Title)
                || string.IsNullOrWhiteSpace(car.Description) || string.IsNullOrWhiteSpace(car.Plant)
                || !Enum.IsDefined(car.Source) || !Enum.IsDefined(car.Severity)
                || car.OwnerId is null || car.ApproverId is null || car.DueDate is null || car.DueDate < today
                => "Opening requires complete issue details, owner, approver and a due date of today or later.",
            (CarStatus.Containment, CarStatus.RootCauseAnalysis) when string.IsNullOrWhiteSpace(car.ContainmentAction)
                => "Containment action is required.",
            (CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction) when string.IsNullOrWhiteSpace(car.RootCause)
                => "Root cause is required.",
            (CarStatus.CorrectiveAction, CarStatus.Verification) when string.IsNullOrWhiteSpace(car.CorrectiveActionPlan)
                => "Corrective action plan is required.",
            (CarStatus.Verification, CarStatus.Closed) when string.IsNullOrWhiteSpace(car.VerificationNotes)
                => "Verification notes are required.",
            _ => null
        };
    }
}
