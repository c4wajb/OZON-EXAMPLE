using StackExchange.Redis;
using Warehouse.EventBus.Kafka;
using Warehouse.Inventory.API.IntegrationEvents.EventHandling;
using Warehouse.ServiceDefaults;

namespace Warehouse.Inventory.API.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.AddObservability("warehouse-inventory");

        builder.Services.AddDbContext<InventoryContext>(options => options
            .UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
            .UseSnakeCaseNamingConvention());

        builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var redis = ConfigurationOptions.Parse(builder.Configuration.GetConnectionString("Redis")!);

            // do not block startup if redis is down
            redis.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(redis);
        });

        builder.Services.Configure<CacheOptions>(builder.Configuration.GetSection(CacheOptions.SectionName));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IStockCache, RedisStockCache>();
        builder.Services.AddScoped<StockService>();

        builder.Services.AddKafkaEventBus(builder.Configuration);
        builder.Services.AddHostedService<OrderEventsConsumer>();

        builder.Services.AddGrpc();
        builder.Services.AddHealthChecks().AddDbContextCheck<InventoryContext>("postgres");
    }
}
