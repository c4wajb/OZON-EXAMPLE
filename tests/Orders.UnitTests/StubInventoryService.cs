using Warehouse.Orders.API.Infrastructure.Services;

namespace Warehouse.Orders.UnitTests;

internal sealed class StubInventoryService(ReservationOutcome outcome = ReservationOutcome.Reserved) : IInventoryService
{
    public List<Guid> Released { get; } = [];

    public Task<ReservationOutcome> ReserveAsync(
        Guid orderId,
        string warehouseId,
        string sku,
        int quantity,
        CancellationToken cancellationToken) => Task.FromResult(outcome);

    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        Released.Add(orderId);
        return Task.CompletedTask;
    }
}
