using Warehouse.EventBus.Events;

namespace Warehouse.Orders.API.Application.IntegrationEvents;

public class OrdersIntegrationEventService(OrdersContext context, TimeProvider clock) : IOrdersIntegrationEventService
{
    public const string Topic = "orders.events";

    public void AddAndSaveEvent<TEvent>(string partitionKey, TEvent integrationEvent)
        where TEvent : IntegrationEvent
        => context.IntegrationEventLog.Add(
            IntegrationEventLogEntry.Create(Topic, partitionKey, integrationEvent, clock));
}
