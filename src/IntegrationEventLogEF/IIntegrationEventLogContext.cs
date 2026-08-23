using Microsoft.EntityFrameworkCore;

namespace Warehouse.IntegrationEventLog;

public interface IIntegrationEventLogContext
{
    DbSet<IntegrationEventLogEntry> IntegrationEventLog { get; }
}
