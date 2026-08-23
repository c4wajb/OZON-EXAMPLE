namespace Warehouse.Shared.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(string topic, string key, string type, string payload, CancellationToken cancellationToken);
}
