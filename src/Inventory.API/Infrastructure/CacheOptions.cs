namespace Warehouse.Inventory.API.Infrastructure;

public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    public TimeSpan StockTtl { get; init; } = TimeSpan.FromSeconds(30);
}
