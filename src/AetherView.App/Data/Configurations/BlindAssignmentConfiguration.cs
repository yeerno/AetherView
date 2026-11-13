using AetherView.App.Domain.Entities;
using AetherView.App.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class BlindAssignmentConfiguration : IEntityTypeConfiguration<BlindAssignment>
{
    public void Configure(EntityTypeBuilder<BlindAssignment> builder)
    {
        builder.ToTable("BlindAssignments");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).ValueGeneratedNever();
        builder.Property(assignment => assignment.CreatedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.Property(assignment => assignment.WarmImageId).IsRequired();
        builder.Property(assignment => assignment.ColdImageId).IsRequired();
        builder.Property(assignment => assignment.OutcomeAImageId).IsRequired();
        builder.Property(assignment => assignment.OutcomeBImageId).IsRequired();
        builder.HasIndex(assignment => assignment.ProjectId).IsUnique();
        builder.HasOne<ImageAsset>().WithMany().HasForeignKey(assignment => assignment.WarmImageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ImageAsset>().WithMany().HasForeignKey(assignment => assignment.ColdImageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ImageAsset>().WithMany().HasForeignKey(assignment => assignment.OutcomeAImageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ImageAsset>().WithMany().HasForeignKey(assignment => assignment.OutcomeBImageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
