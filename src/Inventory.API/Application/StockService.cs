using Microsoft.EntityFrameworkCore;
using Npgsql;
using Warehouse.Inventory.Domain;
using Warehouse.Inventory.Infrastructure;

namespace Warehouse.Inventory.Application;

public sealed class StockService(
    InventoryDbContext database,
    IStockCache cache,
    TimeProvider clock,
    ILogger<StockService> logger)
{
    private const int MaxAttempts = 3;
    private const string UniqueViolation = "23505";

    public async Task<StockSnapshot?> GetStockAsync(string warehouseId, string sku, CancellationToken cancellationToken)
    {
        if (await cache.GetAsync(warehouseId, sku) is { } cached)
        {
            return cached;
        }

        var stock = await database.StockItems
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.WarehouseId == warehouseId && s.Sku == sku, cancellationToken);

        if (stock is null)
        {
            return null;
        }

        var snapshot = new StockSnapshot(warehouseId, sku, stock.Available, stock.Reserved);
        await cache.SetAsync(snapshot);
        return snapshot;
    }

    public async Task<ReserveResult> ReserveAsync(
        Guid orderId,
        string warehouseId,
        string sku,
        int quantity,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var known = await database.Reservations
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.OrderId == orderId, cancellationToken);

            if (known is not null)
            {
                return await ReplayAsync(known, cancellationToken);
            }

            var stock = await database.StockItems
                .FirstOrDefaultAsync(s => s.WarehouseId == warehouseId && s.Sku == sku, cancellationToken);

            if (stock is null)
            {
                return new ReserveResult(ReserveStatus.UnknownSku, 0);
            }

            if (!stock.TryReserve(quantity))
            {
                return new ReserveResult(ReserveStatus.InsufficientStock, stock.Available);
            }

            database.Reservations.Add(Reservation.Hold(orderId, warehouseId, sku, quantity, clock.GetUtcNow()));

            if (!await TrySaveAsync(attempt, cancellationToken))
            {
                continue;
            }

            await cache.InvalidateAsync(warehouseId, sku);
            return new ReserveResult(ReserveStatus.Reserved, stock.Available);
        }
    }

    // false = nothing to release, normal case for a redelivered event
    public async Task<bool> ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var hold = await database.Reservations
                .FirstOrDefaultAsync(r => r.OrderId == orderId, cancellationToken);

            if (hold is null)
            {
                logger.LogWarning("Release requested for unknown reservation {OrderId}", orderId);
                return false;
            }

            if (!hold.TryRelease(clock.GetUtcNow()))
            {
                return false;
            }

            var stock = await database.StockItems.FirstAsync(
                s => s.WarehouseId == hold.WarehouseId && s.Sku == hold.Sku,
                cancellationToken);

            stock.ReleaseReserved(hold.Quantity);

            if (!await TrySaveAsync(attempt, cancellationToken))
            {
                continue;
            }

            await cache.InvalidateAsync(stock.WarehouseId, stock.Sku);
            return true;
        }
    }

    private async Task<ReserveResult> ReplayAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        var snapshot = await GetStockAsync(reservation.WarehouseId, reservation.Sku, cancellationToken);
        var status = reservation.IsReleased ? ReserveStatus.OrderClosed : ReserveStatus.Reserved;
        return new ReserveResult(status, snapshot?.Available ?? 0);
    }

    // false = lost a race, caller retries on fresh state
    private async Task<bool> TrySaveAsync(int attempt, CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (attempt < MaxAttempts && IsLostRace(exception))
        {
            logger.LogDebug(exception, "Stock write lost a race on attempt {Attempt}, retrying", attempt);
            database.ChangeTracker.Clear();
            return false;
        }
    }

    private static bool IsLostRace(Exception exception) => exception switch
    {
        // someone else touched the same stock row
        DbUpdateConcurrencyException => true,

        // duplicate reservation for the same order id, replay path handles it
        DbUpdateException { InnerException: PostgresException { SqlState: UniqueViolation } } => true,
        _ => false,
    };
}
