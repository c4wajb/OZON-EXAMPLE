using Warehouse.Orders.Domain;

namespace Warehouse.Orders.UnitTests;

public class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Place_creates_a_placed_order()
    {
        var order = Order.Place("dc-msk-fresh-1", "MILK-1L", 2, Now);

        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(Now, order.CreatedAt);
        Assert.Null(order.CancelledAt);
    }

    [Fact]
    public void TryCancel_cancels_a_placed_order()
    {
        var order = Order.Place("dc-msk-fresh-1", "MILK-1L", 2, Now);
        var cancelledAt = Now.AddMinutes(1);

        Assert.True(order.TryCancel(cancelledAt));
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(cancelledAt, order.CancelledAt);
    }

    [Fact]
    public void TryCancel_leaves_an_already_cancelled_order_untouched()
    {
        var order = Order.Place("dc-msk-fresh-1", "MILK-1L", 2, Now);
        order.TryCancel(Now.AddMinutes(1));

        Assert.False(order.TryCancel(Now.AddMinutes(2)));
        Assert.Equal(Now.AddMinutes(1), order.CancelledAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Place_rejects_a_non_positive_quantity(int quantity)
        => Assert.Throws<ArgumentOutOfRangeException>(() => Order.Place("dc-msk-fresh-1", "MILK-1L", quantity, Now));

    [Fact]
    public void Place_rejects_a_blank_warehouse()
        => Assert.Throws<ArgumentException>(() => Order.Place(" ", "MILK-1L", 1, Now));
}
