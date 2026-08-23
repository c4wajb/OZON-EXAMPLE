namespace Warehouse.Orders.API.Application.Behaviors;

// The command, its domain events and the integration event log entry all commit together or not at all.
public class TransactionBehavior<TRequest, TResponse>(
    OrdersContext context,
    ILogger<TransactionBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (context.HasActiveTransaction)
        {
            return await next(cancellationToken);
        }

        var strategy = context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.BeginTransactionAsync(cancellationToken);
            logger.LogDebug("Begin transaction {TransactionId} for {CommandName}", transaction!.TransactionId, typeof(TRequest).Name);

            var response = await next(cancellationToken);

            await context.CommitTransactionAsync(transaction, cancellationToken);
            return response;
        });
    }
}
