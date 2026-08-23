namespace Warehouse.Orders.Application;

public enum ReservationOutcome
{
    Reserved,
    InsufficientStock,
    UnknownSku,
}

public interface IInventoryGateway
{
    Task<ReservationOutcome> ReserveAsync(
        Guid orderId,
        string warehouseId,
        string sku,
        int quantity,
        CancellationToken cancellationToken);

    Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken);
}
