using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Warehouse.Shared.Messaging;

namespace Warehouse.Shared.Outbox;

internal sealed class OutboxProcessor<TContext>(
    IServiceScopeFactory scopeFactory,
    IEventPublisher publisher,
    IOptions<OutboxOptions> options,
    TimeProvider clock,
    ILogger<OutboxProcessor<TContext>> logger) : BackgroundService
    where TContext : DbContext, IOutboxDbContext
{
    private readonly OutboxOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay;

            try
            {
                var published = await DispatchBatchAsync(stoppingToken);

                // full batch means there is likely more waiting
                if (published == _options.BatchSize)
                {
                    continue;
                }

                delay = _options.PollingInterval;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox dispatch failed, retrying in {Delay}", _options.RetryDelay);
                delay = _options.RetryDelay;
            }

            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task<int> DispatchBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var batch = await context.OutboxMessages
            .FromSqlRaw(OutboxSql.ClaimBatch, _options.BatchSize)
            .ToListAsync(cancellationToken);

        if (batch.Count == 0)
        {
            return 0;
        }

        foreach (var message in batch)
        {
            await publisher.PublishAsync(message.Topic, message.Key, message.Type, message.Payload, cancellationToken);
            message.MarkPublished(clock.GetUtcNow());
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogDebug("Dispatched {Count} outbox messages", batch.Count);
        return batch.Count;
    }
}
