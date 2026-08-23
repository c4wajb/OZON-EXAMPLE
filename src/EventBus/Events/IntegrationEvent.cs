using System.Text.Json.Serialization;

namespace Warehouse.EventBus.Events;

public record IntegrationEvent
{
    [JsonInclude]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [JsonInclude]
    public DateTimeOffset CreationDate { get; set; } = DateTimeOffset.UtcNow;
}
