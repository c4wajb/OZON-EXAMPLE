using System.Text.Json;
using Warehouse.Contracts;
using Warehouse.Contracts.Events;
using Warehouse.Shared;
using Warehouse.Shared.Outbox;

namespace Warehouse.Orders.Tests;

public class OutboxMessageTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 23, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeProvider Clock = new FixedClock(Now);

    [Fact]
    public void Create_names_the_message_after_the_event_type()
    {
        var message = OutboxMessage.Create(Topics.OrderEvents, "key", NewEvent(), Clock);

        Assert.Equal(nameof(OrderPlaced), message.Type);
        Assert.Equal(Topics.OrderEvents, message.Topic);
        Assert.Equal(Now, message.OccurredAt);
        Assert.Null(message.PublishedAt);
    }

    [Fact]
    public void Create_round_trips_the_payload()
    {
        var @event = NewEvent();

        var message = OutboxMessage.Create(Topics.OrderEvents, @event.OrderId.ToString(), @event, Clock);
        var restored = JsonSerializer.Deserialize<OrderPlaced>(message.Payload, Json.Options);

        Assert.Equal(@event, restored);
    }

    [Fact]
    public void Create_rejects_a_blank_partition_key()
        => Assert.Throws<ArgumentException>(() => OutboxMessage.Create(Topics.OrderEvents, " ", NewEvent(), Clock));

    [Fact]
    public void MarkPublished_records_the_dispatch_time()
    {
        var message = OutboxMessage.Create(Topics.OrderEvents, "key", NewEvent(), Clock);

        message.MarkPublished(Now.AddSeconds(1));

        Assert.Equal(Now.AddSeconds(1), message.PublishedAt);
    }

    private static OrderPlaced NewEvent()
        => new(Guid.CreateVersion7(), "dc-msk-fresh-1", "MILK-1L", 2, Now);
}
