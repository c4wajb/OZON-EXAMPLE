namespace Warehouse.Contracts.Events;

public sealed record OrderPlaced(
    Guid OrderId,
    string WarehouseId,
    string Sku,
    int Quantity,
    DateTimeOffset PlacedAt);

public sealed record OrderCancelled(
    Guid OrderId,
    DateTimeOffset CancelledAt);
