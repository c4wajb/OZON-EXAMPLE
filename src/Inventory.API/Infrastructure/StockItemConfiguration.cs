using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Warehouse.Inventory.Domain;

namespace Warehouse.Inventory.Infrastructure;

internal sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable("stock_items");
        builder.HasKey(item => new { item.WarehouseId, item.Sku });

        builder.Property(item => item.WarehouseId).HasMaxLength(64);
        builder.Property(item => item.Sku).HasMaxLength(64);
        builder.Ignore(item => item.Available);

        // maps onto the xmin system column, no extra column in the table
        builder.Property(item => item.Version).IsRowVersion();

        builder.ToTable(table => table.HasCheckConstraint(
            "ck_stock_items_reserved_within_quantity",
            "reserved >= 0 AND reserved <= quantity"));

        builder.HasData(
            new { WarehouseId = "dc-msk-fresh-1", Sku = "MILK-1L", Quantity = 480, Reserved = 0 },
            new { WarehouseId = "dc-msk-fresh-1", Sku = "BREAD-500G", Quantity = 260, Reserved = 0 },
            new { WarehouseId = "dc-spb-fresh-2", Sku = "MILK-1L", Quantity = 120, Reserved = 0 });
    }
}
