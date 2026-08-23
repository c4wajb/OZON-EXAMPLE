namespace Warehouse.Orders.API.Application.Models;

public record OrderViewModel(
    Guid Id,
    string WarehouseId,
    string Sku,
    int Quantity,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt)
{
    public static OrderViewModel From(Order order) => new(
        order.Id,
        order.WarehouseId,
        order.Sku,
        order.Quantity,
        order.Status.ToString(),
        order.CreatedAt,
        order.CancelledAt);
}
