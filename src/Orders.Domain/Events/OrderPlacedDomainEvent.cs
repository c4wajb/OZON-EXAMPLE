using Warehouse.Orders.Domain.AggregatesModel.OrderAggregate;

namespace Warehouse.Orders.Domain.Events;

public record OrderPlacedDomainEvent(Order Order) : INotification;
