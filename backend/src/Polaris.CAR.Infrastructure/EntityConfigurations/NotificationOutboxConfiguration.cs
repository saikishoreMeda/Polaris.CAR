using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Infrastructure.Identity;

namespace Polaris.CAR.Infrastructure.EntityConfigurations;

internal sealed class NotificationOutboxConfiguration : IEntityTypeConfiguration<NotificationOutbox>
{
    public void Configure(EntityTypeBuilder<NotificationOutbox> b)
    {
        b.ToTable("NotificationOutbox");
        b.HasIndex(x => x.DeduplicationKey).IsUnique();
        b.HasIndex(x => new { x.Status, x.NextAttemptAt });
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.DeduplicationKey).HasMaxLength(256);
        b.Property(x => x.Recipient).HasMaxLength(320);
        b.Property(x => x.LastError).HasMaxLength(1000);
        b.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.NoAction);
    }
}
