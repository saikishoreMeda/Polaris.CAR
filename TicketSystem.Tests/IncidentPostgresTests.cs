using Microsoft.EntityFrameworkCore;
using TicketSystem.Data;
using TicketSystem.Middleware;
using TicketSystem.Models.Incidents;
using TicketSystem.Services;

namespace TicketSystem.Tests;

public sealed class IncidentPostgresTests
{
    [PostgresFact]
    public async Task IncidentChangesAreAuditedAndHistorySurvivesDeletion()
    {
        var options = new DbContextOptionsBuilder<CarIncidentDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("INCIDENT_TEST_DB_URL"))
            .Options;
        await using var db = new CarIncidentDbContext(options);
        var role = await db.UserRoles.SingleAsync(item => item.RoleName == "Initiator");
        var user = new User
        {
            Name = "Integration test",
            Email = $"{Guid.NewGuid():N}@example.test",
            Password = "test-hash",
            UserRoleId = role.Id
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        try
        {
            var actor = new CurrentUser(user.Id, role.RoleName);
            var service = new IncidentService(db);
            var request = new IncidentRequest { Title = "Original", Description = "Details" };
            var created = await service.CreateIncidentAsync(request, actor, CancellationToken.None);
            Assert.StartsWith("CAR-", created.Number);
            Assert.Equal(user.Id, created.InitiatorId);

            var initial = Assert.Single(await service.GetAuditAsync(created.Id, CancellationToken.None));
            Assert.Equal("Created", initial.Action);
            Assert.Equal(user.Id, initial.ActorId);
            Assert.Equal("Initiator", initial.ActorRole);
            Assert.Equal("Original", initial.Changes.GetProperty("Title").GetProperty("new").GetString());

            await service.UpdateIncidentAsync(created.Id, request, actor, CancellationToken.None);
            Assert.Single(await service.GetAuditAsync(created.Id, CancellationToken.None));

            var updated = await service.UpdateIncidentAsync(
                created.Id, request with { Title = "Updated" }, actor, CancellationToken.None);
            Assert.Equal("Updated", updated?.Title);
            var changes = (await service.GetAuditAsync(created.Id, CancellationToken.None))[1].Changes;
            Assert.Equal("Original", changes.GetProperty("Title").GetProperty("old").GetString());
            Assert.Equal("Updated", changes.GetProperty("Title").GetProperty("new").GetString());

            await Assert.ThrowsAsync<IncidentAssignmentException>(() => service.UpdateIncidentAsync(
                created.Id, request with { OwnerId = int.MaxValue }, actor, CancellationToken.None));
            Assert.Equal(2, (await service.GetAuditAsync(created.Id, CancellationToken.None)).Count);

            Assert.True(await service.DeleteIncidentAsync(created.Id, actor, CancellationToken.None));
            Assert.Null(await service.GetIncidentByIdAsync(created.Id, CancellationToken.None));
            var history = await service.GetAuditAsync(created.Id, CancellationToken.None);
            Assert.Equal(3, history.Count);
            Assert.Equal("Deleted", history[2].Action);
            Assert.Equal("Updated", history[2].Changes.GetProperty("Title").GetProperty("old").GetString());
        }
        finally
        {
            await using var cleanup = new CarIncidentDbContext(options);
            await cleanup.Audits.Where(item => item.ActorId == user.Id).ExecuteDeleteAsync();
            await cleanup.Incidents.Where(item => item.InitiatorId == user.Id).ExecuteDeleteAsync();
            await cleanup.Users.Where(item => item.Id == user.Id).ExecuteDeleteAsync();
        }
    }

    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("INCIDENT_TEST_DB_URL")))
            {
                Skip = "Set INCIDENT_TEST_DB_URL to a dedicated, migrated PostgreSQL test database.";
            }
        }
    }
}
