using Microsoft.EntityFrameworkCore;

namespace TicketSystem.Data;

public sealed class CarIncidentDbContext(DbContextOptions<CarIncidentDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Audit> Audits => Set<Audit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(user => user.Email).IsUnique();

        modelBuilder.Entity<Audit>(audit =>
        {
            audit.Property(item => item.Changes).HasColumnType("jsonb");
            audit.HasIndex(item => new { item.IncidentId, item.Id });
            audit.HasOne(item => item.Actor).WithMany()
                .HasForeignKey(item => item.ActorId).OnDelete(DeleteBehavior.ClientNoAction);
        });

        modelBuilder.Entity<Incident>(incident =>
        {
            incident.Property(item => item.CreatedAt).HasDefaultValueSql("now()");
            incident.Property(item => item.Number)
                .HasComputedColumnSql("""
                    'CAR-' || EXTRACT(YEAR FROM "CreatedAt" AT TIME ZONE 'UTC')::integer::text || '-' ||
                    lpad("Id"::text, GREATEST(6, length("Id"::text)), '0')
                    """, stored: true)
                .IsRequired();
            incident.HasIndex(item => item.Number).IsUnique();
            incident.HasOne(item => item.Initiator).WithMany()
                .HasForeignKey(item => item.InitiatorId).OnDelete(DeleteBehavior.ClientNoAction);
            incident.HasOne(item => item.Owner).WithMany()
                .HasForeignKey(item => item.OwnerId).OnDelete(DeleteBehavior.ClientNoAction);
            incident.HasOne(item => item.Approver).WithMany()
                .HasForeignKey(item => item.ApproverId).OnDelete(DeleteBehavior.ClientNoAction);
        });
    }
}
