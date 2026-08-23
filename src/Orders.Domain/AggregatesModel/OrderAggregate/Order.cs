namespace Warehouse.Orders.Domain.AggregatesModel.OrderAggregate;

public class Order : Entity, IAggregateRoot
{
    private string _warehouseId = null!;
    private string _sku = null!;
    private int _quantity;
    private OrderStatus _status;
    private DateTimeOffset _createdAt;
    private DateTimeOffset? _cancelledAt;

    protected Order()
    {
    }

    public Order(string warehouseId, string sku, int quantity, DateTimeOffset placedAt)
    {
        if (string.IsNullOrWhiteSpace(warehouseId))
        {
            throw new OrdersDomainException("Warehouse id is required.");
        }

        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new OrdersDomainException("SKU is required.");
        }

        if (quantity <= 0)
        {
            throw new OrdersDomainException($"Quantity must be positive, got {quantity}.");
        }

        Id = Guid.CreateVersion7();
        _warehouseId = warehouseId;
        _sku = sku;
        _quantity = quantity;
        _status = OrderStatus.Placed;
        _createdAt = placedAt;

        AddDomainEvent(new OrderPlacedDomainEvent(this));
    }

    public string WarehouseId => _warehouseId;

    public string Sku => _sku;

    public int Quantity => _quantity;

    public OrderStatus Status => _status;

    public DateTimeOffset CreatedAt => _createdAt;

    public DateTimeOffset? CancelledAt => _cancelledAt;

    public bool TryCancel(DateTimeOffset cancelledAt)
    {
        if (_status is not OrderStatus.Placed)
        {
            return false;
        }

        _status = OrderStatus.Cancelled;
        _cancelledAt = cancelledAt;

        AddDomainEvent(new OrderCancelledDomainEvent(this));
        return true;
    }
}
