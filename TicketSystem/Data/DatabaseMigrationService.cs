using Microsoft.EntityFrameworkCore;

namespace TicketSystem.Data;

public sealed class DatabaseMigrationService(
    IServiceScopeFactory scopeFactory,
    ILogger<DatabaseMigrationService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Checking and applying database migrations.");

        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CarIncidentDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);

        logger.LogInformation("Database migrations are up to date.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
