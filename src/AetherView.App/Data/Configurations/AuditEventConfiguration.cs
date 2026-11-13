using AetherView.App.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AetherView.App.Data.Configurations;

internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("AuditEvents");
        builder.HasKey(auditEvent => auditEvent.Id);
        builder.Property(auditEvent => auditEvent.Id).ValueGeneratedNever();
        builder.Property(auditEvent => auditEvent.Type).HasConversion<int>().IsRequired();
        builder.Property(auditEvent => auditEvent.OccurredAt).HasConversion(SqliteConversions.DateTimeOffsetToUtcTicks);
        builder.HasIndex(auditEvent => new { auditEvent.ProjectId, auditEvent.OccurredAt });
    }
}
