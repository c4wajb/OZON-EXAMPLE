namespace Warehouse.Orders.Infrastructure;

internal static class MediatorExtension
{
    // Domain events fire inside the same transaction as the state change that raised them.
    public static async Task DispatchDomainEventsAsync(this IMediator mediator, OrdersContext context)
    {
        var entities = context.ChangeTracker
            .Entries<Entity>()
            .Where(entry => entry.Entity.DomainEvents.Count != 0)
            .Select(entry => entry.Entity)
            .ToList();

        var domainEvents = entities.SelectMany(entity => entity.DomainEvents).ToList();
        entities.ForEach(entity => entity.ClearDomainEvents());

        foreach (var domainEvent in domainEvents)
        {
            await mediator.Publish(domainEvent);
        }
    }
}
