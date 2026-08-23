namespace Warehouse.Shared.Outbox;

internal static class OutboxSql
{
    internal const string Table = "outbox_messages";

    // SKIP LOCKED so several dispatcher replicas do not block on each other
    internal const string ClaimBatch = $$"""
        SELECT * FROM {{Table}}
        WHERE published_at IS NULL
        ORDER BY occurred_at
        LIMIT {0}
        FOR UPDATE SKIP LOCKED
        """;
}
