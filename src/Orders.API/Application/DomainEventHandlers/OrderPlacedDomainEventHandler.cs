using Warehouse.Orders.API.Application.IntegrationEvents.Events;
using Warehouse.Orders.Domain.Events;

namespace Warehouse.Orders.API.Application.DomainEventHandlers;

public class OrderPlacedDomainEventHandler(IOrdersIntegrationEventService integrationEvents)
    : INotificationHandler<OrderPlacedDomainEvent>
{
    public Task Handle(OrderPlacedDomainEvent notification, CancellationToken cancellationToken)
    {
        var order = notification.Order;

        integrationEvents.AddAndSaveEvent(
            order.Id.ToString(),
            new OrderPlacedIntegrationEvent(order.Id, order.WarehouseId, order.Sku, order.Quantity, order.CreatedAt));

        return Task.CompletedTask;
    }
}
