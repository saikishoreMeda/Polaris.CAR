using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Polaris.CAR.Application.Interfaces;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Infrastructure.Identity;

namespace Polaris.CAR.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IApplicationDbContext
{
    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();
    public DbSet<CarHistory> CarHistory => Set<CarHistory>();
    public DbSet<CarAttachment> CarAttachments => Set<CarAttachment>();
    public DbSet<NotificationOutbox> NotificationOutbox => Set<NotificationOutbox>();

    IQueryable<CorrectiveAction> IApplicationDbContext.Cars => CorrectiveActions.AsNoTracking();
    IQueryable<CarHistory> IApplicationDbContext.History => CarHistory.AsNoTracking();
    IQueryable<CarAttachment> IApplicationDbContext.Attachments => CarAttachments.AsNoTracking();
    IQueryable<NotificationOutbox> IApplicationDbContext.Outbox => NotificationOutbox.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.HasSequence<long>("CarNumberSequence").StartsAt(1001);
        model.Entity<ApplicationUser>().Property(x => x.DisplayName).HasMaxLength(200);
        model.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}

