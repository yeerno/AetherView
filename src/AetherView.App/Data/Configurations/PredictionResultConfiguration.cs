using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class PredictionResultConfiguration : IEntityTypeConfiguration<PredictionResult>
{
    public void Configure(EntityTypeBuilder<PredictionResult> builder)
    {
        builder.ToTable("PredictionResults");
        builder.HasKey(prediction => prediction.Id);
        builder.Property(prediction => prediction.Id).ValueGeneratedNever();
        builder.Property(prediction => prediction.Decision).HasConversion<int>().IsRequired();
        builder.Property(prediction => prediction.AlgorithmVersion).HasMaxLength(100).IsRequired();
        builder.Property(prediction => prediction.CalculatedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.HasIndex(prediction => prediction.ProjectId).IsUnique();
    }
}
