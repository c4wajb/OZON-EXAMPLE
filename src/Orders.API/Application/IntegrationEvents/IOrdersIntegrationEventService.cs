using Warehouse.EventBus.Events;

namespace Warehouse.Orders.API.Application.IntegrationEvents;

public interface IOrdersIntegrationEventService
{
    // Writes the event into the log inside the caller's transaction; the dispatcher takes it from there.
    void AddAndSaveEvent<TEvent>(string partitionKey, TEvent integrationEvent)
        where TEvent : IntegrationEvent;
}
