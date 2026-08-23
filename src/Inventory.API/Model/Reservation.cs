namespace Warehouse.Inventory.API.Model;

// Order id is the primary key - that is what makes Reserve/Release idempotent.
public sealed class Reservation
{
    private Reservation()
    {
    }

    public Guid OrderId { get; private init; }

    public string WarehouseId { get; private init; } = null!;

    public string Sku { get; private init; } = null!;

    public int Quantity { get; private init; }

    public bool IsReleased { get; private set; }

    public DateTimeOffset CreatedAt { get; private init; }

    public DateTimeOffset? ReleasedAt { get; private set; }

    public static Reservation Hold(Guid orderId, string warehouseId, string sku, int quantity, DateTimeOffset at)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        return new Reservation
        {
            OrderId = orderId,
            WarehouseId = warehouseId,
            Sku = sku,
            Quantity = quantity,
            CreatedAt = at,
        };
    }

    public bool TryRelease(DateTimeOffset at)
    {
        if (IsReleased)
        {
            return false;
        }

        IsReleased = true;
        ReleasedAt = at;
        return true;
    }
}
