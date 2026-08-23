namespace Warehouse.Orders.API.Infrastructure.Services;

public enum ReservationOutcome
{
    Reserved,
    InsufficientStock,
    UnknownSku,
}

public interface IInventoryService
{
    Task<ReservationOutcome> ReserveAsync(
        Guid orderId,
        string warehouseId,
        string sku,
        int quantity,
        CancellationToken cancellationToken);

    Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken);
}
