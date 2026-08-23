using Warehouse.Orders.Application;

namespace Warehouse.Orders.UnitTests;

internal sealed class StubInventoryGateway(ReservationOutcome outcome = ReservationOutcome.Reserved) : IInventoryGateway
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
