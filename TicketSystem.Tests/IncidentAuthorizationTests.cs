using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketSystem.Controllers;
using TicketSystem.Data;
using TicketSystem.Middleware;
using TicketSystem.Models.Auth;
using TicketSystem.Models.Incidents;

namespace TicketSystem.Tests;

public sealed class IncidentAuthorizationTests
{
    [Theory]
    [InlineData(RegistrationRoles.Owner, 1, new[] { 1, 2, 3, 4 })]
    [InlineData(RegistrationRoles.Approver, 1, new[] { 1, 2, 3, 4 })]
    [InlineData(RegistrationRoles.Initiator, 1, new[] { 1, 3 })]
    [InlineData(RegistrationRoles.Initiator, 2, new[] { 2 })]
    [InlineData(RegistrationRoles.Initiator, 3, new int[0])]
    [InlineData("Other", 1, new[] { 1, 3 })]
    public async Task ListReturnsOnlyPermittedIncidents(string role, int userId, int[] expectedIds)
    {
        await using var db = new CarIncidentDbContext(
            new DbContextOptionsBuilder<CarIncidentDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
        foreach (var (id, initiatorId) in new (int, int?)[] { (3, 1), (2, 2), (1, 1), (4, null) })
        {
            var incident = new Incident
            {
                Id = id,
                InitiatorId = initiatorId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.Incidents.Add(incident);
            db.Entry(incident).Property(item => item.Number).CurrentValue = $"CAR-{id}";
        }
        await db.SaveChangesAsync();
        var controller = CreateController(new IncidentService(db), userId, role);

        var result = await controller.GetAll(CancellationToken.None);

        var response = Assert.IsType<OkObjectResult>(result.Result);
        var incidents = Assert.IsAssignableFrom<IReadOnlyList<IncidentResponse>>(response.Value);
        Assert.Equal(expectedIds, incidents.Select(item => item.Id));
    }

    [Theory]
    [InlineData(RegistrationRoles.Initiator, 1, 1, true)]
    [InlineData(RegistrationRoles.Initiator, 1, 2, false)]
    [InlineData(RegistrationRoles.Initiator, 1, null, false)]
    [InlineData(RegistrationRoles.Owner, 1, 2, true)]
    [InlineData(RegistrationRoles.Approver, 1, 2, true)]
    [InlineData("Other", 1, 2, false)]
    public async Task GetByIdAllowsCreatorOwnerOrApprover(
        string role, int userId, int? initiatorId, bool allowed)
    {
        var service = new IncidentStub { Incident = CreateIncident(initiatorId) };
        var controller = CreateController(service, userId, role);

        var result = await controller.GetById(10, CancellationToken.None);

        if (allowed)
        {
            Assert.IsType<OkObjectResult>(result.Result);
        }
        else
        {
            Assert.IsType<ForbidResult>(result.Result);
        }
    }

    [Fact]
    public async Task GetByIdReturnsNotFoundForMissingIncident()
    {
        var controller = CreateController(new IncidentStub(), 1, RegistrationRoles.Initiator);

        var result = await controller.GetById(10, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Theory]
    [InlineData(RegistrationRoles.Owner, true)]
    [InlineData(RegistrationRoles.Approver, false)]
    [InlineData(RegistrationRoles.Initiator, false)]
    [InlineData("Other", false)]
    public async Task DeleteRequiresOwner(string role, bool allowed)
    {
        var service = new IncidentStub { DeleteResult = true };
        var controller = CreateController(service, 1, role);

        var result = await controller.Delete(10, CancellationToken.None);

        if (allowed)
        {
            Assert.IsType<NoContentResult>(result);
        }
        else
        {
            Assert.IsType<ForbidResult>(result);
        }
        Assert.Equal(allowed, service.DeleteCalled);
    }

    [Fact]
    public async Task OwnerDeletingMissingIncidentGetsNotFound()
    {
        var controller = CreateController(new IncidentStub(), 1, RegistrationRoles.Owner);

        var result = await controller.Delete(10, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    private static IncidentController CreateController(IIncident service, int userId, string role)
    {
        var context = new DefaultHttpContext();
        context.Items[typeof(CurrentUser)] = new CurrentUser(userId, role);
        return new IncidentController(service) { ControllerContext = new ControllerContext { HttpContext = context } };
    }

    private static IncidentResponse CreateIncident(int? initiatorId) => new(
        Id: 10, Number: "CAR-2026-000010", Title: "Title", Description: "Description",
        Source: null, Severity: null, Plant: null, Line: null, PartNumber: null,
        InitiatorId: initiatorId, OwnerId: null, ApproverId: null, DueDate: null,
        ContainmentAction: null, RootCause: null, CorrectiveActionPlan: null, VerificationNotes: null,
        Status: null, CreatedAt: DateTimeOffset.UtcNow, UpdatedAt: DateTimeOffset.UtcNow,
        ClosedAt: null, CancellationComment: null);

    private sealed class IncidentStub : IIncident
    {
        public IncidentResponse? Incident { get; init; }
        public bool DeleteResult { get; init; }
        public bool DeleteCalled { get; private set; }

        public Task<IncidentResponse?> GetIncidentByIdAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(Incident);

        public Task<IReadOnlyList<IncidentResponse>> GetAllIncidentsAsync(
            CurrentUser actor, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> DeleteIncidentAsync(int id, CurrentUser actor, CancellationToken cancellationToken)
        {
            DeleteCalled = true;
            return Task.FromResult(DeleteResult);
        }

        public Task<IncidentResponse> CreateIncidentAsync(
            IncidentRequest request, CurrentUser actor, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IncidentResponse?> UpdateIncidentAsync(
            int id, IncidentRequest request, CurrentUser actor, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<IncidentAuditResponse>> GetAuditAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
