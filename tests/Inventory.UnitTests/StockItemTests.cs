using Warehouse.Inventory.API.Model;

namespace Warehouse.Inventory.UnitTests;

public class StockItemTests
{
    [Fact]
    public void Create_starts_with_everything_available()
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 10);

        Assert.Equal(10, item.Quantity);
        Assert.Equal(0, item.Reserved);
        Assert.Equal(10, item.Available);
    }

    [Fact]
    public void TryReserve_moves_quantity_from_available_to_reserved()
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 10);

        Assert.True(item.TryReserve(4));
        Assert.Equal(4, item.Reserved);
        Assert.Equal(6, item.Available);
        Assert.Equal(10, item.Quantity);
    }

    [Fact]
    public void TryReserve_allows_taking_the_last_item()
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 3);

        Assert.True(item.TryReserve(3));
        Assert.Equal(0, item.Available);
    }

    [Fact]
    public void TryReserve_refuses_to_oversell()
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 3);
        item.TryReserve(2);

        Assert.False(item.TryReserve(2));
        Assert.Equal(2, item.Reserved);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryReserve_rejects_non_positive_quantities(int quantity)
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => item.TryReserve(quantity));
    }

    [Fact]
    public void ReleaseReserved_returns_quantity_to_the_available_pool()
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 10);
        item.TryReserve(6);

        item.ReleaseReserved(6);

        Assert.Equal(0, item.Reserved);
        Assert.Equal(10, item.Available);
    }

    [Fact]
    public void ReleaseReserved_rejects_releasing_more_than_is_held()
    {
        var item = StockItem.Create("dc-msk-fresh-1", "MILK-1L", 10);
        item.TryReserve(2);

        Assert.Throws<InvalidOperationException>(() => item.ReleaseReserved(3));
        Assert.Equal(2, item.Reserved);
    }

    [Fact]
    public void Create_rejects_a_negative_quantity()
        => Assert.Throws<ArgumentOutOfRangeException>(() => StockItem.Create("dc-msk-fresh-1", "MILK-1L", -1));

    [Fact]
    public void Create_rejects_a_blank_sku()
        => Assert.Throws<ArgumentException>(() => StockItem.Create("dc-msk-fresh-1", "  ", 1));
}
