using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Polaris.CAR.Domain.Entities;
using Polaris.CAR.Infrastructure.Identity;

namespace Polaris.CAR.Infrastructure.EntityConfigurations;

internal sealed class CorrectiveActionConfiguration : IEntityTypeConfiguration<CorrectiveAction>
{
    public void Configure(EntityTypeBuilder<CorrectiveAction> b)
    {
        b.ToTable("CorrectiveActions");
        b.HasIndex(x => x.CarNumber).IsUnique();
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.Severity);
        b.HasIndex(x => x.OwnerId);
        b.HasIndex(x => x.ApproverId);
        b.HasIndex(x => x.DueDate);
        b.HasIndex(x => x.Plant);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
        b.Property(x => x.Source).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.Severity).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.CarNumber).HasMaxLength(40);
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.Plant).HasMaxLength(150);
        b.Property(x => x.Line).HasMaxLength(100);
        b.Property(x => x.PartNumber).HasMaxLength(100);
        b.Property(x => x.ContainmentAction).HasMaxLength(4000);
        b.Property(x => x.RootCause).HasMaxLength(4000);
        b.Property(x => x.CorrectiveActionPlan).HasMaxLength(4000);
        b.Property(x => x.VerificationNotes).HasMaxLength(4000);
        b.Property(x => x.CancellationComment).HasMaxLength(4000);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.InitiatorId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ApproverId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.NoAction);
    }
}

