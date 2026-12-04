using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Infrastructure.Identity;

namespace Polaris.CAR.Infrastructure.EntityConfigurations;

internal sealed class CarAttachmentConfiguration : IEntityTypeConfiguration<CarAttachment>
{
    public void Configure(EntityTypeBuilder<CarAttachment> b)
    {
        b.ToTable("CarAttachments", t => t.HasCheckConstraint("CK_CarAttachments_Size", "[SizeBytes] > 0 AND [SizeBytes] <= 26214400"));
        b.HasQueryFilter(x => x.DeletedAt == null);
        b.HasIndex(x => x.StorageKey).IsUnique();
        b.Property(x => x.Sha256).HasMaxLength(64).IsFixedLength();
        b.Property(x => x.FileName).HasMaxLength(255);
        b.Property(x => x.StorageKey).HasMaxLength(255);
        b.Property(x => x.ContentType).HasMaxLength(150);
        b.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DeletedBy).OnDelete(DeleteBehavior.NoAction);
    }
}

