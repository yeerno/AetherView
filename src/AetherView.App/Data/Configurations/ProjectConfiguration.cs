using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<ArvProject>
{
    public void Configure(EntityTypeBuilder<ArvProject> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(project => project.Id);
        builder.Property(project => project.Id).ValueGeneratedNever();
        builder.Property(project => project.Name).HasMaxLength(200).IsRequired();
        builder.Property(project => project.Question).HasMaxLength(1000).IsRequired();
        builder.Property(project => project.OutcomeAName).HasMaxLength(200).IsRequired();
        builder.Property(project => project.OutcomeBName).HasMaxLength(200).IsRequired();
        builder.Property(project => project.EventType).HasMaxLength(64);
        builder.Property(project => project.PlannedTrialCount).IsRequired();
        builder.Property(project => project.Status).HasConversion<int>().IsRequired();
        builder.Property(project => project.ProtocolVersion).HasMaxLength(100).IsRequired();
        builder.Property(project => project.ScoringAlgorithmVersion).HasMaxLength(100).IsRequired();
        builder.Property(project => project.CreatedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.Property(project => project.UpdatedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.Property(project => project.EventStartsAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.Property(project => project.FeedbackAvailableAt)
            .HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.HasIndex(project => project.Status);
        builder.HasIndex(project => project.FeedbackAvailableAt);
        builder.HasOne(project => project.ProtectedAssignment)
            .WithOne()
            .HasForeignKey<BlindAssignment>(assignment => assignment.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(project => project.ProtectedAssignment)
            .HasField("blindAssignment")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne(project => project.PredictionResult)
            .WithOne()
            .HasForeignKey<PredictionResult>(prediction => prediction.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(project => project.FeedbackResult)
            .WithOne()
            .HasForeignKey<FeedbackResult>(feedback => feedback.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(project => project.AuditEvents)
            .WithOne()
            .HasForeignKey(auditEvent => auditEvent.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(project => project.AuditEvents)
            .HasField("auditEvents")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
