using System.Text.Json;

namespace Warehouse.Shared.Outbox;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public Guid Id { get; private init; }

    public string Topic { get; private init; } = null!;

    public string Type { get; private init; } = null!;

    public string Key { get; private init; } = null!;

    public string Payload { get; private init; } = null!;

    public DateTimeOffset OccurredAt { get; private init; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public static OutboxMessage Create<TEvent>(string topic, string key, TEvent payload, TimeProvider clock)
        where TEvent : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            Topic = topic,
            Key = key,
            Type = typeof(TEvent).Name,
            Payload = JsonSerializer.Serialize(payload, Json.Options),
            OccurredAt = clock.GetUtcNow(),
        };
    }

    public void MarkPublished(DateTimeOffset publishedAt) => PublishedAt = publishedAt;
}
