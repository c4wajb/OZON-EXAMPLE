using System.Text.Json;
using Warehouse.EventBus.Events;
using Warehouse.IntegrationEventLog;
using Warehouse.Orders.API.Application.IntegrationEvents;
using Warehouse.Orders.API.Application.IntegrationEvents.Events;

namespace Warehouse.Orders.UnitTests;

public class IntegrationEventLogEntryTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeProvider Clock = new FixedClock(Now);

    [Fact]
    public void Entry_is_named_after_the_event_type()
    {
        var entry = IntegrationEventLogEntry.Create(OrdersIntegrationEventService.Topic, "key", NewEvent(), Clock);

        Assert.Equal(nameof(OrderPlacedIntegrationEvent), entry.Type);
        Assert.Equal(OrdersIntegrationEventService.Topic, entry.Topic);
        Assert.Equal(Now, entry.OccurredAt);
        Assert.Null(entry.PublishedAt);
    }

    [Fact]
    public void Payload_round_trips()
    {
        var @event = NewEvent();

        var entry = IntegrationEventLogEntry.Create(
            OrdersIntegrationEventService.Topic,
            @event.OrderId.ToString(),
            @event,
            Clock);

        var restored = JsonSerializer.Deserialize<OrderPlacedIntegrationEvent>(entry.Payload, EventJson.Options);

        Assert.Equal(@event, restored);
    }

    [Fact]
    public void Create_rejects_a_blank_partition_key()
        => Assert.Throws<ArgumentException>(
            () => IntegrationEventLogEntry.Create(OrdersIntegrationEventService.Topic, " ", NewEvent(), Clock));

    [Fact]
    public void MarkPublished_records_the_dispatch_time()
    {
        var entry = IntegrationEventLogEntry.Create(OrdersIntegrationEventService.Topic, "key", NewEvent(), Clock);

        entry.MarkPublished(Now.AddSeconds(1));

        Assert.Equal(Now.AddSeconds(1), entry.PublishedAt);
    }

    private static OrderPlacedIntegrationEvent NewEvent()
        => new(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 2, Now);
}
