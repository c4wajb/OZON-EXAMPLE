using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Warehouse.IntegrationEventLog;

public sealed class IntegrationEventLogEntryConfiguration : IEntityTypeConfiguration<IntegrationEventLogEntry>
{
    public void Configure(EntityTypeBuilder<IntegrationEventLogEntry> builder)
    {
        builder.ToTable(IntegrationEventLogSql.Table);
        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Topic).HasMaxLength(200);
        builder.Property(entry => entry.Type).HasMaxLength(200);
        builder.Property(entry => entry.Key).HasMaxLength(200);
        builder.Property(entry => entry.Payload).HasColumnType("jsonb");

        builder.HasIndex(entry => entry.OccurredAt)
            .HasFilter("published_at IS NULL")
            .HasDatabaseName("ix_integration_event_log_pending");
    }
}
