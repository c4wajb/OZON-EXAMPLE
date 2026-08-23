using System.ComponentModel.DataAnnotations;

namespace Warehouse.Shared.Outbox;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    [Range(1, 1000)]
    public int BatchSize { get; init; } = 100;

    public TimeSpan PollingInterval { get; init; } = TimeSpan.FromMilliseconds(500);

    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(5);
}
