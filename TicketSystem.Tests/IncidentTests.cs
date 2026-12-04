using Microsoft.EntityFrameworkCore;
using TicketSystem.Data;

namespace TicketSystem.Tests;

public sealed class IncidentTests
{
    [Fact]
    public void DeletingTrackedUserDoesNotClearIncidentAssignments()
    {
        using var db = new CarIncidentDbContext(
            new DbContextOptionsBuilder<CarIncidentDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
        var user = new User { Id = 1 };
        var incident = new Incident
        {
            Id = 1,
            Title = "Incident",
            Description = "Description",
            InitiatorId = user.Id,
            OwnerId = user.Id,
            ApproverId = user.Id
        };
        db.Attach(user);
        db.Attach(incident);

        db.Remove(user);
        db.ChangeTracker.DetectChanges();

        Assert.Equal(user.Id, incident.InitiatorId);
        Assert.Equal(user.Id, incident.OwnerId);
        Assert.Equal(user.Id, incident.ApproverId);
    }
}
