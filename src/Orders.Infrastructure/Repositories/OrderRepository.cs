namespace Warehouse.Orders.Infrastructure.Repositories;

public class OrderRepository(OrdersContext context) : IOrderRepository
{
    public IUnitOfWork UnitOfWork => context;

    public Order Add(Order order) => context.Orders.Add(order).Entity;

    public void Update(Order order) => context.Orders.Update(order);

    public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Orders.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
}
