using Warehouse.ServiceDefaults;

namespace Warehouse.Orders.Application;

public static class OrderErrors
{
    public static readonly Error NotFound = new("order_not_found", "Order does not exist.");

    public static readonly Error AlreadyCancelled = new("order_already_cancelled", "Order is already cancelled.");

    public static readonly Error InsufficientStock = new("insufficient_stock", "Not enough stock to fulfil the order.");

    public static readonly Error UnknownSku = new("unknown_sku", "SKU is not stocked in this warehouse.");
}
