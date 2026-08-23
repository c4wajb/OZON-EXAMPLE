namespace Warehouse.Inventory.Application;

public sealed record StockSnapshot(string WarehouseId, string Sku, int Available, int Reserved);
