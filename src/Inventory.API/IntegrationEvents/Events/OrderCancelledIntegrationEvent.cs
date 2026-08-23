using Warehouse.EventBus.Events;

namespace Warehouse.Inventory.API.IntegrationEvents.Events;

// Own copy of the contract on purpose: Orders and Inventory deploy independently.
public record OrderCancelledIntegrationEvent(Guid OrderId, DateTimeOffset CancelledAt) : IntegrationEvent;
