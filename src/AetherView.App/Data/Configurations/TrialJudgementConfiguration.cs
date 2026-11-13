using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class TrialJudgementConfiguration : IEntityTypeConfiguration<TrialJudgement>
{
    public void Configure(EntityTypeBuilder<TrialJudgement> builder)
    {
        builder.ToTable("TrialJudgements");
        builder.HasKey(judgement => judgement.Id);
        builder.Property(judgement => judgement.Id).ValueGeneratedNever();
        builder.Property(judgement => judgement.Notes).HasMaxLength(4000);
        builder.Property(judgement => judgement.JudgedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.HasOne<ImageAsset>().WithMany().HasForeignKey(judgement => judgement.SelectedImageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
