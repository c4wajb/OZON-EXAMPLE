namespace Warehouse.Inventory.API.Model;

public sealed record StockSnapshot(string WarehouseId, string Sku, int Available, int Reserved);
