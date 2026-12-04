using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Infrastructure.Identity;

namespace Polaris.CAR.Infrastructure.EntityConfigurations;

internal sealed class CarHistoryConfiguration : IEntityTypeConfiguration<CarHistory>
{
    public void Configure(EntityTypeBuilder<CarHistory> b)
    {
        b.ToTable("CarHistory", t => t.HasTrigger("TR_CarHistory_AppendOnly"));
        b.HasIndex(x => new { x.CarId, x.OccurredAt });
        b.Property(x => x.EventType).HasMaxLength(60);
        b.Property(x => x.Field).HasMaxLength(100);
        b.Property(x => x.Comment).HasMaxLength(4000);
        b.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.NoAction);
    }
}
