using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class ImageAssetConfiguration : IEntityTypeConfiguration<ImageAsset>
{
    public void Configure(EntityTypeBuilder<ImageAsset> builder)
    {
        builder.ToTable("Images");
        builder.HasKey(image => image.Id);
        builder.Property(image => image.Id).ValueGeneratedNever();
        builder.Property(image => image.StorageKey).HasMaxLength(100).IsRequired();
        builder.HasIndex(image => image.StorageKey).IsUnique();
        builder.Property(image => image.Temperature).HasConversion<int>().IsRequired();
        builder.Property(image => image.CreatedAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.Property(image => image.ContentHash).HasMaxLength(64);
        builder.HasIndex(image => image.ContentHash).IsUnique();
        builder.Property(image => image.IsEnabled).HasDefaultValue(true).IsRequired();
        builder.Property(image => image.UsageCount).HasDefaultValue(0).IsRequired();
        builder.Property(image => image.LastUsedAt)
            .HasConversion(SqliteConversions.NullableDateTimeOffsetToUtcTicks);
    }
}
