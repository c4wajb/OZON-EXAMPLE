using Microsoft.EntityFrameworkCore;

namespace Warehouse.Shared.Outbox;

public interface IOutboxDbContext
{
    DbSet<OutboxMessage> OutboxMessages { get; }
}
