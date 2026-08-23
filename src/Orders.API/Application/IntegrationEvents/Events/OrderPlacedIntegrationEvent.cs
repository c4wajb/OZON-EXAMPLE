using Warehouse.EventBus.Events;

namespace Warehouse.Orders.API.Application.IntegrationEvents.Events;

public record OrderPlacedIntegrationEvent(
    Guid OrderId,
    string WarehouseId,
    string Sku,
    int Quantity,
    DateTimeOffset PlacedAt) : IntegrationEvent;
