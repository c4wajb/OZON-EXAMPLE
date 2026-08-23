using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using Warehouse.EventBus.Abstractions;

namespace Warehouse.EventBus.Kafka;

internal sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;

    public KafkaEventPublisher(IOptions<KafkaOptions> options)
    {
        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
            CompressionType = CompressionType.Lz4,
            LingerMs = 5,
        }).Build();
    }

    public async Task PublishAsync(string topic, string key, string type, string payload, CancellationToken cancellationToken)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = payload,
            Headers = [new Header(MessageHeaders.EventType, Encoding.UTF8.GetBytes(type))],
        };

        await _producer.ProduceAsync(topic, message, cancellationToken);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
