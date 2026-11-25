using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class TrialConfiguration : IEntityTypeConfiguration<ArvTrial>
{
    public void Configure(EntityTypeBuilder<ArvTrial> builder)
    {
        builder.ToTable("Trials");
        builder.HasKey(trial => trial.Id);
        builder.Property(trial => trial.Id).ValueGeneratedNever();
        builder.Property(trial => trial.Status).HasConversion<int>().IsRequired();
        builder.Property(trial => trial.StartedAt).HasConversion(SqliteConversions.NullableDateTimeOffsetToUtcTicks);
        builder.Property(trial => trial.CompletedAt).HasConversion(SqliteConversions.NullableDateTimeOffsetToUtcTicks);
        builder.Property(trial => trial.Notes).HasMaxLength(10000);
        builder.Property(trial => trial.ElapsedSeconds).HasDefaultValue(0).IsRequired();
        builder.Property(trial => trial.DrawingKey).HasMaxLength(100);
        builder.HasIndex(trial => new { trial.ProjectId, trial.SequenceNumber }).IsUnique();
        builder.HasOne<ArvProject>().WithMany().HasForeignKey(trial => trial.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<TrialJudgement>().WithOne().HasForeignKey<TrialJudgement>(judgement => judgement.TrialId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
