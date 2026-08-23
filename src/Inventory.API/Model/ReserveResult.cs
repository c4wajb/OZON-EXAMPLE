namespace Warehouse.Inventory.API.Model;

public enum ReserveStatus
{
    Reserved,
    InsufficientStock,
    UnknownSku,
    OrderClosed,
}

public readonly record struct ReserveResult(ReserveStatus Status, int Available);
