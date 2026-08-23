using Microsoft.EntityFrameworkCore;
using Warehouse.Orders.Domain;
using Warehouse.IntegrationEventLog;

namespace Warehouse.Orders.Infrastructure;

public class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options), IIntegrationEventLogContext
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<IntegrationEventLogEntry> IntegrationEventLog => Set<IntegrationEventLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new IntegrationEventLogEntryConfiguration());
    }
}
