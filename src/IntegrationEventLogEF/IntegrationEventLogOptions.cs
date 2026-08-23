using System.ComponentModel.DataAnnotations;

namespace Warehouse.IntegrationEventLog;

public sealed class IntegrationEventLogOptions
{
    public const string SectionName = "IntegrationEventLog";

    [Range(1, 1000)]
    public int BatchSize { get; init; } = 100;

    public TimeSpan PollingInterval { get; init; } = TimeSpan.FromMilliseconds(500);

    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(5);
}
