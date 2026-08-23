using Warehouse.EventBus.Events;

namespace Warehouse.Orders.API.Application.IntegrationEvents.Events;

public record OrderCancelledIntegrationEvent(Guid OrderId, DateTimeOffset CancelledAt) : IntegrationEvent;
