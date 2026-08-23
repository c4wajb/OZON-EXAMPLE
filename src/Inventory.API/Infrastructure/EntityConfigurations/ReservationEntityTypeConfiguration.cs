using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace Warehouse.Inventory.API.Infrastructure.EntityConfigurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations");
        builder.HasKey(reservation => reservation.OrderId);

        builder.Property(reservation => reservation.WarehouseId).HasMaxLength(64);
        builder.Property(reservation => reservation.Sku).HasMaxLength(64);

        builder.HasOne<StockItem>()
            .WithMany()
            .HasForeignKey(reservation => new { reservation.WarehouseId, reservation.Sku })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
