using Warehouse.Orders.Domain.AggregatesModel.OrderAggregate;
using Warehouse.Orders.Domain.Events;
using Warehouse.Orders.Domain.Exceptions;

namespace Warehouse.Orders.UnitTests;

public class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Placing_an_order_raises_the_domain_event()
    {
        var order = new Order("dc-msk-fresh-1", "MILK-1L", 2, Now);

        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(Now, order.CreatedAt);
        Assert.Null(order.CancelledAt);
        Assert.Single(order.DomainEvents, @event => @event is OrderPlacedDomainEvent);
    }

    [Fact]
    public void TryCancel_cancels_a_placed_order_and_raises_the_domain_event()
    {
        var order = new Order("dc-msk-fresh-1", "MILK-1L", 2, Now);
        order.ClearDomainEvents();
        var cancelledAt = Now.AddMinutes(1);

        Assert.True(order.TryCancel(cancelledAt));
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(cancelledAt, order.CancelledAt);
        Assert.Single(order.DomainEvents, @event => @event is OrderCancelledDomainEvent);
    }

    [Fact]
    public void TryCancel_leaves_an_already_cancelled_order_untouched()
    {
        var order = new Order("dc-msk-fresh-1", "MILK-1L", 2, Now);
        order.TryCancel(Now.AddMinutes(1));
        order.ClearDomainEvents();

        Assert.False(order.TryCancel(Now.AddMinutes(2)));
        Assert.Equal(Now.AddMinutes(1), order.CancelledAt);
        Assert.Empty(order.DomainEvents);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Placing_an_order_rejects_a_non_positive_quantity(int quantity)
        => Assert.Throws<OrdersDomainException>(() => new Order("dc-msk-fresh-1", "MILK-1L", quantity, Now));

    [Fact]
    public void Placing_an_order_rejects_a_blank_warehouse()
        => Assert.Throws<OrdersDomainException>(() => new Order(" ", "MILK-1L", 1, Now));

    [Fact]
    public void Placing_an_order_rejects_a_blank_sku()
        => Assert.Throws<OrdersDomainException>(() => new Order("dc-msk-fresh-1", "  ", 1, Now));

    [Fact]
    public void Orders_with_the_same_id_are_equal()
    {
        var order = new Order("dc-msk-fresh-1", "MILK-1L", 1, Now);
        var other = new Order("dc-msk-fresh-1", "MILK-1L", 1, Now);

        Assert.Equal(order, order);
        Assert.NotEqual(order, other);
    }
}
