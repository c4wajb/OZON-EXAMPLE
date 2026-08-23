namespace Warehouse.Inventory.API.Services;

// Must never throw: a cache miss is fine, a dead cache should not take the service down.
public interface IStockCache
{
    Task<StockSnapshot?> GetAsync(string warehouseId, string sku);

    Task SetAsync(StockSnapshot snapshot);

    Task InvalidateAsync(string warehouseId, string sku);
}
