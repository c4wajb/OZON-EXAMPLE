namespace Warehouse.Orders.API.Application.Queries;

// Reads bypass the aggregate and the repository on purpose - nothing here changes state.
public interface IOrderQueries
{
    Task<OrderViewModel?> GetOrderAsync(Guid id, CancellationToken cancellationToken);
}
