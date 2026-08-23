namespace Warehouse.Orders.Domain;

public enum OrderStatus
{
    Placed = 1,
    Cancelled = 2,
}

public sealed class Order
{
    private Order()
    {
    }

    public Guid Id { get; private init; }

    public string WarehouseId { get; private init; } = null!;

    public string Sku { get; private init; } = null!;

    public int Quantity { get; private init; }

    public OrderStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private init; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public static Order Place(string warehouseId, string sku, int quantity, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(warehouseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        return new Order
        {
            Id = Guid.CreateVersion7(),
            WarehouseId = warehouseId,
            Sku = sku,
            Quantity = quantity,
            Status = OrderStatus.Placed,
            CreatedAt = at,
        };
    }

    public bool TryCancel(DateTimeOffset at)
    {
        if (Status is not OrderStatus.Placed)
        {
            return false;
        }

        Status = OrderStatus.Cancelled;
        CancelledAt = at;
        return true;
    }
}
