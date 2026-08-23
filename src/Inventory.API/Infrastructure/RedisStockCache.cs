using System.Text.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Warehouse.Inventory.Application;

namespace Warehouse.Inventory.Infrastructure;

internal sealed class RedisStockCache(
    IConnectionMultiplexer redis,
    IOptions<CacheOptions> options,
    ILogger<RedisStockCache> logger) : IStockCache
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly TimeSpan _ttl = options.Value.StockTtl;

    public async Task<StockSnapshot?> GetAsync(string warehouseId, string sku)
    {
        try
        {
            var cached = await redis.GetDatabase().StringGetAsync(Key(warehouseId, sku));
            return cached.IsNullOrEmpty
                ? null
                : JsonSerializer.Deserialize<StockSnapshot>(cached.ToString(), SerializerOptions);
        }
        catch (Exception exception) when (IsCacheFailure(exception))
        {
            logger.LogWarning(exception, "Stock cache read failed for {WarehouseId}/{Sku}", warehouseId, sku);
            return null;
        }
    }

    public async Task SetAsync(StockSnapshot snapshot)
    {
        try
        {
            var payload = JsonSerializer.Serialize(snapshot, SerializerOptions);
            await redis.GetDatabase().StringSetAsync(Key(snapshot.WarehouseId, snapshot.Sku), payload, _ttl);
        }
        catch (Exception exception) when (IsCacheFailure(exception))
        {
            logger.LogWarning(exception, "Stock cache write failed for {WarehouseId}/{Sku}", snapshot.WarehouseId, snapshot.Sku);
        }
    }

    public async Task InvalidateAsync(string warehouseId, string sku)
    {
        try
        {
            await redis.GetDatabase().KeyDeleteAsync(Key(warehouseId, sku));
        }
        catch (Exception exception) when (IsCacheFailure(exception))
        {
            // TTL still bounds how long the stale entry can live
            logger.LogWarning(exception, "Stock cache invalidation failed for {WarehouseId}/{Sku}", warehouseId, sku);
        }
    }

    private static RedisKey Key(string warehouseId, string sku) => $"stock:{warehouseId}:{sku}";

    private static bool IsCacheFailure(Exception exception)
        => exception is RedisException or TimeoutException or JsonException;
}
