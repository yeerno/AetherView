using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class FeedbackResultConfiguration : IEntityTypeConfiguration<FeedbackResult>
{
    public void Configure(EntityTypeBuilder<FeedbackResult> builder)
    {
        builder.ToTable("FeedbackResults");
        builder.HasKey(feedback => feedback.Id);
        builder.Property(feedback => feedback.Id).ValueGeneratedNever();
        builder.Property(feedback => feedback.ActualOutcome).HasConversion<int>().IsRequired();
        builder.Property(feedback => feedback.AvailableAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.Property(feedback => feedback.RevealedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.HasIndex(feedback => feedback.ProjectId).IsUnique();
        builder.HasOne<ImageAsset>().WithMany().HasForeignKey(feedback => feedback.RevealedImageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
