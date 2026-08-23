using System.Text.Json;
using Microsoft.Extensions.Options;
using Warehouse.Contracts;
using Warehouse.Contracts.Events;
using Warehouse.Inventory.Application;
using Warehouse.Shared;
using Warehouse.Shared.Messaging;

namespace Warehouse.Inventory.Messaging;

internal sealed class OrderEventsConsumer(
    IServiceScopeFactory scopeFactory,
    IOptions<KafkaOptions> options,
    IEventPublisher publisher,
    ILogger<OrderEventsConsumer> logger)
    : KafkaConsumer(options, publisher, logger)
{
    protected override string Topic => Topics.OrderEvents;

    protected override async Task HandleAsync(string type, string payload, CancellationToken cancellationToken)
    {
        if (type != nameof(OrderCancelled))
        {
            return;
        }

        var @event = JsonSerializer.Deserialize<OrderCancelled>(payload, Json.Options)
            ?? throw new InvalidOperationException($"{nameof(OrderCancelled)} payload is empty.");

        await using var scope = scopeFactory.CreateAsyncScope();
        var stock = scope.ServiceProvider.GetRequiredService<StockService>();

        await stock.ReleaseAsync(@event.OrderId, cancellationToken);
    }
}
