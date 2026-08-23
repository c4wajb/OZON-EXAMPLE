using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Warehouse.Shared.Messaging;

// At-least-once: commit happens after the handler, failures go to {topic}.dlq.
public abstract class KafkaConsumer : BackgroundService
{
    private readonly KafkaOptions _options;
    private readonly IEventPublisher _publisher;
    private readonly ILogger _logger;

    protected KafkaConsumer(IOptions<KafkaOptions> options, IEventPublisher publisher, ILogger logger)
    {
        _options = options.Value;
        _publisher = publisher;
        _logger = logger;
    }

    protected abstract string Topic { get; }

    protected abstract Task HandleAsync(string type, string payload, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.ConsumerGroup,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
        }).Build();

        consumer.Subscribe(Topic);
        _logger.LogInformation("Subscribed to {Topic} as {Group}", Topic, _options.ConsumerGroup);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);
                if (result?.Message is null)
                {
                    continue;
                }

                await ConsumeAsync(result, stoppingToken);
                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException)
        {
            // shutting down
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task ConsumeAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
    {
        var type = ReadEventType(result.Message);

        try
        {
            await HandleAsync(type, result.Message.Value, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Handling {Type} from {Topic} failed, moving to DLQ", type, Topic);
            await _publisher.PublishAsync($"{Topic}.dlq", result.Message.Key, type, result.Message.Value, cancellationToken);
        }
    }

    private static string ReadEventType(Message<string, string> message)
    {
        if (message.Headers is not null && message.Headers.TryGetLastBytes(MessageHeaders.EventType, out var value))
        {
            return Encoding.UTF8.GetString(value);
        }

        return string.Empty;
    }
}
