using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Warehouse.Contracts.Events;
using Warehouse.Orders.Application;
using Warehouse.Orders.Domain;
using Warehouse.Orders.Infrastructure;

namespace Warehouse.Orders.UnitTests;

public sealed class OrderServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);

    private readonly OrdersDbContext _database = NewDatabase<OrdersDbContext>(options => new OrdersDbContext(options));

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task PlaceAsync_stores_the_order_together_with_its_event()
    {
        var service = NewService(_database, new StubInventoryGateway());

        var result = await service.PlaceAsync("dc-msk-fresh-1", "MILK-1L", 2, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Placed, result.Value.Status);

        var stored = await _database.Orders.SingleAsync(TestContext.Current.CancellationToken);
        var message = await _database.IntegrationEventLog.SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(result.Value.Id, stored.Id);
        Assert.Equal(nameof(OrderPlaced), message.Type);
        Assert.Equal(stored.Id.ToString(), message.Key);
    }

    [Fact]
    public async Task PlaceAsync_writes_nothing_when_stock_runs_out()
    {
        var service = NewService(_database, new StubInventoryGateway(ReservationOutcome.InsufficientStock));

        var result = await service.PlaceAsync("dc-msk-fresh-1", "MILK-1L", 2, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(OrderErrors.InsufficientStock, result.Error);
        Assert.Empty(await _database.Orders.ToListAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await _database.IntegrationEventLog.ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PlaceAsync_reports_an_unknown_sku_separately()
    {
        var service = NewService(_database, new StubInventoryGateway(ReservationOutcome.UnknownSku));

        var result = await service.PlaceAsync("dc-msk-fresh-1", "NOPE", 2, TestContext.Current.CancellationToken);

        Assert.Equal(OrderErrors.UnknownSku, result.Error);
    }

    [Fact]
    public async Task PlaceAsync_releases_the_reservation_when_the_order_cannot_be_persisted()
    {
        using var failing = NewDatabase<FailingOrdersDbContext>(options => new FailingOrdersDbContext(options));
        var inventory = new StubInventoryGateway();
        var service = NewService(failing, inventory);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => service.PlaceAsync("dc-msk-fresh-1", "MILK-1L", 2, TestContext.Current.CancellationToken));

        Assert.Single(inventory.Released);
    }

    [Fact]
    public async Task CancelAsync_cancels_the_order_and_emits_the_event()
    {
        var service = NewService(_database, new StubInventoryGateway());
        var placed = await service.PlaceAsync("dc-msk-fresh-1", "MILK-1L", 2, TestContext.Current.CancellationToken);

        var result = await service.CancelAsync(placed.Value.Id, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, result.Value.Status);

        var types = await _database.IntegrationEventLog
            .Select(message => message.Type)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, types.Count);
        Assert.Contains(nameof(OrderPlaced), types);
        Assert.Contains(nameof(OrderCancelled), types);
    }

    [Fact]
    public async Task CancelAsync_does_not_emit_a_second_event_for_a_cancelled_order()
    {
        var service = NewService(_database, new StubInventoryGateway());
        var placed = await service.PlaceAsync("dc-msk-fresh-1", "MILK-1L", 2, TestContext.Current.CancellationToken);
        await service.CancelAsync(placed.Value.Id, TestContext.Current.CancellationToken);

        var result = await service.CancelAsync(placed.Value.Id, TestContext.Current.CancellationToken);

        Assert.Equal(OrderErrors.AlreadyCancelled, result.Error);
        Assert.Equal(2, await _database.IntegrationEventLog.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CancelAsync_reports_an_unknown_order()
    {
        var service = NewService(_database, new StubInventoryGateway());

        var result = await service.CancelAsync(Guid.CreateVersion7(), TestContext.Current.CancellationToken);

        Assert.Equal(OrderErrors.NotFound, result.Error);
    }

    private static OrderService NewService(OrdersDbContext database, IInventoryGateway inventory)
        => new(database, inventory, new FixedClock(Now), NullLogger<OrderService>.Instance);

    private static TContext NewDatabase<TContext>(Func<DbContextOptions<OrdersDbContext>, TContext> factory)
        where TContext : OrdersDbContext
        => factory(new DbContextOptionsBuilder<OrdersDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    private sealed class FailingOrdersDbContext(DbContextOptions<OrdersDbContext> options) : OrdersDbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => throw new DbUpdateException("write failed");
    }
}
