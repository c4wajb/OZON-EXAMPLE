namespace Warehouse.Orders.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository : IRepository<Order>
{
    Order Add(Order order);

    void Update(Order order);

    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default);
}
