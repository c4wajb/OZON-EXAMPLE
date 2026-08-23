using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Warehouse.Orders.Domain;

namespace Warehouse.Orders.Infrastructure;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);

        builder.Property(order => order.WarehouseId).HasMaxLength(64);
        builder.Property(order => order.Sku).HasMaxLength(64);
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(32);

        builder.HasIndex(order => new { order.WarehouseId, order.CreatedAt });
    }
}
