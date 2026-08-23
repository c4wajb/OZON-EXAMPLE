using Microsoft.EntityFrameworkCore;
using Warehouse.Orders.API.Application.Commands;
using Warehouse.Orders.API.Application.Models;
using Warehouse.Orders.Domain.AggregatesModel.OrderAggregate;
using Warehouse.Orders.Domain.SeedWork;

namespace Warehouse.Orders.UnitTests;

public class CancelOrderCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Cancels_a_placed_order()
    {
        var order = new Order("dc-msk-fresh-1", "MILK-1L", 2, Now);
        var repository = new InMemoryOrderRepository(order);
        var handler = new CancelOrderCommandHandler(repository, new FixedClock(Now));

        var result = await handler.Handle(new CancelOrderCommand(order.Id), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Cancelled", result.Value.Status);
        Assert.Equal(1, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Reports_an_already_cancelled_order_and_saves_nothing()
    {
        var order = new Order("dc-msk-fresh-1", "MILK-1L", 2, Now);
        order.TryCancel(Now);
        var repository = new InMemoryOrderRepository(order);
        var handler = new CancelOrderCommandHandler(repository, new FixedClock(Now));

        var result = await handler.Handle(new CancelOrderCommand(order.Id), TestContext.Current.CancellationToken);

        Assert.Equal(OrderErrors.AlreadyCancelled, result.Error);
        Assert.Equal(0, repository.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Reports_an_unknown_order()
    {
        var repository = new InMemoryOrderRepository();
        var handler = new CancelOrderCommandHandler(repository, new FixedClock(Now));

        var result = await handler.Handle(
            new CancelOrderCommand(Guid.CreateVersion7()),
            TestContext.Current.CancellationToken);

        Assert.Equal(OrderErrors.NotFound, result.Error);
    }

    private sealed class InMemoryOrderRepository(params Order[] orders) : IOrderRepository
    {
        public CountingUnitOfWork UnitOfWork { get; } = new();

        IUnitOfWork IRepository<Order>.UnitOfWork => UnitOfWork;

        public Order Add(Order order) => order;

        public void Update(Order order)
        {
        }

        public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(orders.FirstOrDefault(order => order.Id == id));
    }

    private sealed class CountingUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

        public Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(true);
        }

        public void Dispose()
        {
        }
    }
}