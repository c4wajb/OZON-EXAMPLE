using Warehouse.Orders.API.Infrastructure.Services;

namespace Warehouse.Orders.API.Application.Commands;

public class PlaceOrderCommandHandler(
    IOrderRepository repository,
    IInventoryService inventory,
    TimeProvider clock,
    ILogger<PlaceOrderCommandHandler> logger) : IRequestHandler<PlaceOrderCommand, Result<OrderViewModel>>
{
    public async Task<Result<OrderViewModel>> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        var order = new Order(request.WarehouseId, request.Sku, request.Quantity, clock.GetUtcNow());

        var outcome = await inventory.ReserveAsync(
            order.Id,
            request.WarehouseId,
            request.Sku,
            request.Quantity,
            cancellationToken);

        if (outcome is not ReservationOutcome.Reserved)
        {
            return Result<OrderViewModel>.Fail(outcome is ReservationOutcome.UnknownSku
                ? OrderErrors.UnknownSku
                : OrderErrors.InsufficientStock);
        }

        try
        {
            repository.Add(order);
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            // stock is held by a reservation nobody will ever reference now
            logger.LogError(exception, "Persisting order {OrderId} failed, releasing its reservation", order.Id);
            await inventory.ReleaseAsync(order.Id, CancellationToken.None);
            throw;
        }

        return Result<OrderViewModel>.Ok(OrderViewModel.From(order));
    }
}
