using Warehouse.Orders.API.Application.IntegrationEvents.Events;
using Warehouse.Orders.Domain.Events;

namespace Warehouse.Orders.API.Application.DomainEventHandlers;

public class OrderCancelledDomainEventHandler(IOrdersIntegrationEventService integrationEvents)
    : INotificationHandler<OrderCancelledDomainEvent>
{
    public Task Handle(OrderCancelledDomainEvent notification, CancellationToken cancellationToken)
    {
        var order = notification.Order;

        integrationEvents.AddAndSaveEvent(
            order.Id.ToString(),
            new OrderCancelledIntegrationEvent(order.Id, order.CancelledAt!.Value));

        return Task.CompletedTask;
    }
}
