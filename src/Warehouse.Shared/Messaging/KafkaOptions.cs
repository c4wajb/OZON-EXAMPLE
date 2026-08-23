using System.ComponentModel.DataAnnotations;

namespace Warehouse.Shared.Messaging;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    [Required]
    public string BootstrapServers { get; init; } = string.Empty;

    // empty for producer-only services
    public string ConsumerGroup { get; init; } = string.Empty;
}
