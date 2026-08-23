namespace Warehouse.Orders.API.Application.Commands;

public record CancelOrderCommand(Guid OrderId) : IRequest<Result<OrderViewModel>>;
