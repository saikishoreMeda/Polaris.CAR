using Polaris.CAR.Domain.BusinessRules;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Domain.Enums;

namespace Polaris.CAR.UnitTests;

public class CarWorkflowTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);

    [Theory]
    [InlineData(CarStatus.Draft, CarStatus.Open, WorkflowActor.Initiator)]
    [InlineData(CarStatus.Open, CarStatus.Containment, WorkflowActor.AssignedOwner)]
    [InlineData(CarStatus.Containment, CarStatus.RootCauseAnalysis, WorkflowActor.AssignedOwner)]
    [InlineData(CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction, WorkflowActor.AssignedOwner)]
    [InlineData(CarStatus.CorrectiveAction, CarStatus.Verification, WorkflowActor.AssignedOwner)]
    [InlineData(CarStatus.Verification, CarStatus.Closed, WorkflowActor.Approver)]
    public void AuthorizesOnlyTheNextForwardStage(CarStatus from, CarStatus to, WorkflowActor actor)
    {
        var forward = CarWorkflow.From(from).Single(step => !step.RequiresComment);
        Assert.Equal(to, forward.To);
        Assert.Equal(actor, forward.Actor);
    }

    [Theory]
    [InlineData(CarStatus.Containment, CarStatus.RootCauseAnalysis)]
    [InlineData(CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction)]
    [InlineData(CarStatus.CorrectiveAction, CarStatus.Verification)]
    [InlineData(CarStatus.Verification, CarStatus.Closed)]
    public void MissingRequiredStageNotesBlockProgress(CarStatus from, CarStatus to)
    {
        var step = CarWorkflow.From(from).Single(step => step.To == to);
        var car = new CorrectiveAction { Status = from };
        Assert.NotNull(CarWorkflow.Validate(car, step, Today, null));
        car.ContainmentAction = car.RootCause = car.CorrectiveActionPlan = car.VerificationNotes = "Synthetic finding";
        Assert.Null(CarWorkflow.Validate(car, step, Today, null));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    public void OpeningRequiresCurrentOrFutureDueDate(int offset, bool allowed)
    {
        var step = CarWorkflow.From(CarStatus.Draft).Single(step => step.To == CarStatus.Open);
        var car = new CorrectiveAction
        {
            Title = "Demo CAR", Description = "Synthetic issue", Plant = "Fixture plant",
            OwnerId = "fixture-owner", ApproverId = "fixture-approver", DueDate = Today.AddDays(offset)
        };
        Assert.Equal(allowed, CarWorkflow.Validate(car, step, Today, null) is null);
        car.ApproverId = null;
        Assert.NotNull(CarWorkflow.Validate(car, step, Today, null));
    }

    [Theory]
    [InlineData(CarStatus.Verification, CarStatus.CorrectiveAction)]
    [InlineData(CarStatus.Draft, CarStatus.Cancelled)]
    [InlineData(CarStatus.Containment, CarStatus.Cancelled)]
    public void RejectionAndCancellationRequireComment(CarStatus from, CarStatus to)
    {
        var step = CarWorkflow.From(from).Single(step => step.To == to);
        Assert.Equal(WorkflowActor.Approver, step.Actor);
        Assert.NotNull(CarWorkflow.Validate(new CorrectiveAction(), step, Today, " "));
        Assert.Null(CarWorkflow.Validate(new CorrectiveAction(), step, Today, "Synthetic reason"));
    }

    [Theory]
    [InlineData(CarStatus.Closed)]
    [InlineData(CarStatus.Cancelled)]
    public void TerminalStatesHaveNoTransitions(CarStatus status) => Assert.Empty(CarWorkflow.From(status));
}
