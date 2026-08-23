using Microsoft.EntityFrameworkCore;
using Warehouse.Contracts;
using Warehouse.Contracts.Events;
using Warehouse.Orders.Domain;
using Warehouse.Orders.Infrastructure;
using Warehouse.ServiceDefaults;
using Warehouse.IntegrationEventLog;

namespace Warehouse.Orders.Application;

public sealed class OrderService(
    OrdersDbContext database,
    IInventoryGateway inventory,
    TimeProvider clock,
    ILogger<OrderService> logger)
{
    public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken)
        => database.Orders.AsNoTracking().FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<Result<Order>> PlaceAsync(
        string warehouseId,
        string sku,
        int quantity,
        CancellationToken cancellationToken)
    {
        var order = Order.Place(warehouseId, sku, quantity, clock.GetUtcNow());

        var outcome = await inventory.ReserveAsync(order.Id, warehouseId, sku, quantity, cancellationToken);
        if (outcome is not ReservationOutcome.Reserved)
        {
            return Result<Order>.Fail(outcome is ReservationOutcome.UnknownSku
                ? OrderErrors.UnknownSku
                : OrderErrors.InsufficientStock);
        }

        try
        {
            database.Orders.Add(order);
            database.IntegrationEventLog.Add(IntegrationEventLogEntry.Create(
                Topics.OrderEvents,
                order.Id.ToString(),
                new OrderPlaced(order.Id, warehouseId, sku, quantity, order.CreatedAt),
                clock));

            await database.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            // stock is held by a reservation nobody will ever reference now
            logger.LogError(exception, "Persisting order {OrderId} failed, releasing its reservation", order.Id);
            await inventory.ReleaseAsync(order.Id, CancellationToken.None);
            throw;
        }

        return Result<Order>.Ok(order);
    }

    public async Task<Result<Order>> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await database.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return Result<Order>.Fail(OrderErrors.NotFound);
        }

        var cancelledAt = clock.GetUtcNow();
        if (!order.TryCancel(cancelledAt))
        {
            return Result<Order>.Fail(OrderErrors.AlreadyCancelled);
        }

        // inventory drops the hold when it picks this up from kafka
        database.IntegrationEventLog.Add(IntegrationEventLogEntry.Create(
            Topics.OrderEvents,
            order.Id.ToString(),
            new OrderCancelled(order.Id, cancelledAt),
            clock));

        await database.SaveChangesAsync(cancellationToken);
        return Result<Order>.Ok(order);
    }
}
