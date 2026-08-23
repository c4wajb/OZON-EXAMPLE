using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Warehouse.EventBus.Abstractions;

namespace Warehouse.IntegrationEventLog;

internal sealed class IntegrationEventLogProcessor<TContext>(
    IServiceScopeFactory scopeFactory,
    IEventPublisher publisher,
    IOptions<IntegrationEventLogOptions> options,
    TimeProvider clock,
    ILogger<IntegrationEventLogProcessor<TContext>> logger) : BackgroundService
    where TContext : DbContext, IIntegrationEventLogContext
{
    private readonly IntegrationEventLogOptions _options = options.Value;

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
                logger.LogError(exception, "Integration event log dispatch failed, retrying in {Delay}", _options.RetryDelay);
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

        var batch = await context.IntegrationEventLog
            .FromSqlRaw(IntegrationEventLogSql.ClaimBatch, _options.BatchSize)
            .ToListAsync(cancellationToken);

        if (batch.Count == 0)
        {
            return 0;
        }

        foreach (var entry in batch)
        {
            await publisher.PublishAsync(entry.Topic, entry.Key, entry.Type, entry.Payload, cancellationToken);
            entry.MarkPublished(clock.GetUtcNow());
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogDebug("Dispatched {Count} integration events", batch.Count);
        return batch.Count;
    }
}
