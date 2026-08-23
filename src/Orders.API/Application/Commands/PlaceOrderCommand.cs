namespace Warehouse.Orders.API.Application.Commands;

public record PlaceOrderCommand(string WarehouseId, string Sku, int Quantity)
    : IRequest<Result<OrderViewModel>>;
