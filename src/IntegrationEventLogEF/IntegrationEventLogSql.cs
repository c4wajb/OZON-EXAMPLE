namespace Warehouse.IntegrationEventLog;

internal static class IntegrationEventLogSql
{
    internal const string Table = "integration_event_log";

    // SKIP LOCKED so several dispatcher replicas do not block on each other
    internal const string ClaimBatch = $$"""
        SELECT * FROM {{Table}}
        WHERE published_at IS NULL
        ORDER BY occurred_at
        LIMIT {0}
        FOR UPDATE SKIP LOCKED
        """;
}
