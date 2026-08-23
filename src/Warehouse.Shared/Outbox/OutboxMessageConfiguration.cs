using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Warehouse.Shared.Outbox;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable(OutboxSql.Table);
        builder.HasKey(message => message.Id);

        builder.Property(message => message.Topic).HasMaxLength(200);
        builder.Property(message => message.Type).HasMaxLength(200);
        builder.Property(message => message.Key).HasMaxLength(200);
        builder.Property(message => message.Payload).HasColumnType("jsonb");

        builder.HasIndex(message => message.OccurredAt)
            .HasFilter("published_at IS NULL")
            .HasDatabaseName("ix_outbox_messages_pending");
    }
}
