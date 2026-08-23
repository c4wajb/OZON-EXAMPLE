using System.Text.Json;
using Warehouse.EventBus.Events;

namespace Warehouse.IntegrationEventLog;

public sealed class IntegrationEventLogEntry
{
    private IntegrationEventLogEntry()
    {
    }

    public Guid Id { get; private init; }

    public string Topic { get; private init; } = null!;

    public string Type { get; private init; } = null!;

    public string Key { get; private init; } = null!;

    public string Payload { get; private init; } = null!;

    public DateTimeOffset OccurredAt { get; private init; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public static IntegrationEventLogEntry Create<TEvent>(string topic, string key, TEvent payload, TimeProvider clock)
        where TEvent : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return new IntegrationEventLogEntry
        {
            Id = Guid.CreateVersion7(),
            Topic = topic,
            Key = key,
            Type = typeof(TEvent).Name,
            Payload = JsonSerializer.Serialize(payload, EventJson.Options),
            OccurredAt = clock.GetUtcNow(),
        };
    }

    public void MarkPublished(DateTimeOffset publishedAt) => PublishedAt = publishedAt;
}
