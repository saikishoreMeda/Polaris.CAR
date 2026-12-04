using Microsoft.EntityFrameworkCore;

namespace TicketSystem.Data;

public sealed class CarIncidentDbContext(DbContextOptions<CarIncidentDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(user => user.Email).IsUnique();
    }
}
