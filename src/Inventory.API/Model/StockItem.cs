namespace Warehouse.Inventory.API.Model;

public sealed class StockItem
{
    private StockItem()
    {
    }

    public string WarehouseId { get; private init; } = null!;

    public string Sku { get; private init; } = null!;

    public int Quantity { get; private set; }

    public int Reserved { get; private set; }

    // postgres xmin
    public uint Version { get; private set; }

    public int Available => Quantity - Reserved;

    public static StockItem Create(string warehouseId, string sku, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(warehouseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);

        return new StockItem { WarehouseId = warehouseId, Sku = sku, Quantity = quantity };
    }

    public bool TryReserve(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (quantity > Available)
        {
            return false;
        }

        Reserved += quantity;
        return true;
    }

    public void ReleaseReserved(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (quantity > Reserved)
        {
            throw new InvalidOperationException(
                $"Cannot release {quantity} of {Sku}: only {Reserved} reserved in {WarehouseId}.");
        }

        Reserved -= quantity;
    }
}
