using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Warehouse.Orders.API.Application.Commands;
using Warehouse.Orders.API.Application.Models;
using Warehouse.Orders.API.Infrastructure.Services;
using Warehouse.Orders.Domain.AggregatesModel.OrderAggregate;
using Warehouse.Orders.Domain.SeedWork;

namespace Warehouse.Orders.UnitTests;

public class PlaceOrderCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeOrderRepository _repository = new();

    [Fact]
    public async Task Places_the_order_when_stock_is_reserved()
    {
        var handler = NewHandler(new StubInventoryService());

        var result = await handler.Handle(
            new PlaceOrderCommand("dc-msk-fresh-1", "MILK-1L", 2),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Placed", result.Value.Status);
        Assert.Single(_repository.Added);
        Assert.Equal(1, _repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Saves_nothing_when_stock_runs_out()
    {
        var handler = NewHandler(new StubInventoryService(ReservationOutcome.InsufficientStock));

        var result = await handler.Handle(
            new PlaceOrderCommand("dc-msk-fresh-1", "MILK-1L", 2),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(OrderErrors.InsufficientStock, result.Error);
        Assert.Empty(_repository.Added);
        Assert.Equal(0, _repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Reports_an_unknown_sku_separately()
    {
        var handler = NewHandler(new StubInventoryService(ReservationOutcome.UnknownSku));

        var result = await handler.Handle(
            new PlaceOrderCommand("dc-msk-fresh-1", "NOPE", 2),
            TestContext.Current.CancellationToken);

        Assert.Equal(OrderErrors.UnknownSku, result.Error);
    }

    [Fact]
    public async Task Releases_the_reservation_when_the_order_cannot_be_persisted()
    {
        _repository.UnitOfWork.FailOnSave = true;
        var inventory = new StubInventoryService();
        var handler = NewHandler(inventory);

        await Assert.ThrowsAsync<DbUpdateException>(() => handler.Handle(
            new PlaceOrderCommand("dc-msk-fresh-1", "MILK-1L", 2),
            TestContext.Current.CancellationToken));

        Assert.Single(inventory.Released);
        Assert.Equal(_repository.Added.Single().Id, inventory.Released.Single());
    }

    private PlaceOrderCommandHandler NewHandler(IInventoryService inventory) => new(
        _repository,
        inventory,
        new FixedClock(Now),
        NullLogger<PlaceOrderCommandHandler>.Instance);

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public List<Order> Added { get; } = [];

        public FakeUnitOfWork UnitOfWork { get; } = new();

        IUnitOfWork IRepository<Order>.UnitOfWork => UnitOfWork;

        public Order Add(Order order)
        {
            Added.Add(order);
            return order;
        }

        public void Update(Order order)
        {
        }

        public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Added.FirstOrDefault(order => order.Id == id));
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public bool FailOnSave { get; set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
        {
            if (FailOnSave)
            {
                throw new DbUpdateException("write failed");
            }

            SaveCount++;
            return Task.FromResult(true);
        }

        public void Dispose()
        {
        }
    }
}