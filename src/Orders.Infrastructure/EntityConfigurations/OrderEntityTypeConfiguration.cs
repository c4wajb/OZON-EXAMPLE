using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Warehouse.Orders.Infrastructure.EntityConfigurations;

internal sealed class OrderEntityTypeConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);

        builder.Ignore(order => order.DomainEvents);

        builder.Property<string>("_warehouseId")
            .HasColumnName("warehouse_id")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property<string>("_sku")
            .HasColumnName("sku")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property<int>("_quantity").HasColumnName("quantity").IsRequired();

        builder.Property<OrderStatus>("_status")
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property<DateTimeOffset>("_createdAt").HasColumnName("created_at").IsRequired();
        builder.Property<DateTimeOffset?>("_cancelledAt").HasColumnName("cancelled_at");

        builder.HasIndex("_warehouseId", "_createdAt").HasDatabaseName("ix_orders_warehouse_id_created_at");
    }
}
