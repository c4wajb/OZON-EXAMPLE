namespace Warehouse.EventBus.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync(string topic, string key, string type, string payload, CancellationToken cancellationToken);
}
