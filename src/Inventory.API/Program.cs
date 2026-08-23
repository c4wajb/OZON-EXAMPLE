using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Warehouse.EventBus.Kafka;
using Warehouse.Inventory.Api;
using Warehouse.Inventory.Application;
using Warehouse.Inventory.Infrastructure;
using Warehouse.Inventory.Messaging;
using Warehouse.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("warehouse-inventory");

builder.Services.AddDbContext<InventoryDbContext>(options => options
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
builder.Services.AddHealthChecks().AddDbContextCheck<InventoryDbContext>("postgres");

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await app.MigrateDbContextAsync<InventoryDbContext>();
}

app.MapGrpcService<InventoryGrpcService>();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();