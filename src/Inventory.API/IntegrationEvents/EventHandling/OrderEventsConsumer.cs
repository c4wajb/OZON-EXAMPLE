using System.Text.Json;
using Microsoft.Extensions.Options;
using Warehouse.EventBus.Abstractions;
using Warehouse.EventBus.Events;
using Warehouse.EventBus.Kafka;
using Warehouse.Inventory.API.IntegrationEvents.Events;

namespace Warehouse.Inventory.API.IntegrationEvents.EventHandling;

internal sealed class OrderEventsConsumer(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    IEventPublisher publisher,
    ILogger<OrderEventsConsumer> logger)
    : KafkaConsumer(options, publisher, logger)
{
    public const string OrderEventsTopic = "orders.events";

    protected override string Topic => OrderEventsTopic;

    protected override async Task HandleAsync(string type, string payload, CancellationToken cancellationToken)
    {
        if (type != nameof(OrderCancelledIntegrationEvent))
        {
            return;
        }

        var @event = JsonSerializer.Deserialize<OrderCancelledIntegrationEvent>(payload, EventJson.Options)
            ?? throw new InvalidOperationException($"{nameof(OrderCancelledIntegrationEvent)} payload is empty.");

        await using var scope = scopeFactory.CreateAsyncScope();
        var stock = scope.ServiceProvider.GetRequiredService<StockService>();

        await stock.ReleaseAsync(@event.OrderId, cancellationToken);
    }
}
