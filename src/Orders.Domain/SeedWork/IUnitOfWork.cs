namespace Warehouse.Orders.Domain.SeedWork;

public interface IUnitOfWork : IDisposable
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // Saves and dispatches the domain events raised along the way.
    Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default);
}
