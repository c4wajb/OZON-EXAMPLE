using System.Text.Json;
using Warehouse.Contracts.Events;
using Warehouse.Contracts;
using Warehouse.EventBus.Events;
using Warehouse.IntegrationEventLog;
using Warehouse.ServiceDefaults;

namespace Warehouse.Orders.UnitTests;

public class IntegrationEventLogEntryTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeProvider Clock = new FixedClock(Now);

    [Fact]
    public void Create_names_the_message_after_the_event_type()
    {
        var message = IntegrationEventLogEntry.Create(Topics.OrderEvents, "key", NewEvent(), Clock);

        Assert.Equal(nameof(OrderPlaced), message.Type);
        Assert.Equal(Topics.OrderEvents, message.Topic);
        Assert.Equal(Now, message.OccurredAt);
        Assert.Null(message.PublishedAt);
    }

    [Fact]
    public void Create_round_trips_the_payload()
    {
        var @event = NewEvent();

        var message = IntegrationEventLogEntry.Create(Topics.OrderEvents, @event.OrderId.ToString(), @event, Clock);
        var restored = JsonSerializer.Deserialize<OrderPlaced>(message.Payload, EventJson.Options);

        Assert.Equal(@event, restored);
    }

    [Fact]
    public void Create_rejects_a_blank_partition_key()
        => Assert.Throws<ArgumentException>(() => IntegrationEventLogEntry.Create(Topics.OrderEvents, " ", NewEvent(), Clock));

    [Fact]
    public void MarkPublished_records_the_dispatch_time()
    {
        var message = IntegrationEventLogEntry.Create(Topics.OrderEvents, "key", NewEvent(), Clock);

        message.MarkPublished(Now.AddSeconds(1));

        Assert.Equal(Now.AddSeconds(1), message.PublishedAt);
    }

    private static OrderPlaced NewEvent()
        => new(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 2, Now);
}