namespace Warehouse.Orders.API.Application.Queries;

public class OrderQueries(OrdersContext context) : IOrderQueries
{
    public async Task<OrderViewModel?> GetOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

        return order is null ? null : OrderViewModel.From(order);
    }
}
