namespace Warehouse.Orders.API.Application.Commands;

public class CancelOrderCommandHandler(IOrderRepository repository, TimeProvider clock)
    : IRequestHandler<CancelOrderCommand, Result<OrderViewModel>>
{
    public async Task<Result<OrderViewModel>> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetAsync(request.OrderId, cancellationToken);
        if (order is null)
        {
            return Result<OrderViewModel>.Fail(OrderErrors.NotFound);
        }

        if (!order.TryCancel(clock.GetUtcNow()))
        {
            return Result<OrderViewModel>.Fail(OrderErrors.AlreadyCancelled);
        }

        repository.Update(order);
        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result<OrderViewModel>.Ok(OrderViewModel.From(order));
    }
}
