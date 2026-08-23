using Grpc.Core;
using Grpc.Net.Client.Configuration;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Warehouse.Contracts.Inventory;
using Warehouse.EventBus.Kafka;
using Warehouse.IntegrationEventLog;
using Warehouse.Orders.Api;
using Warehouse.Orders.Application;
using Warehouse.Orders.Infrastructure;
using Warehouse.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("warehouse-orders");

builder.Services.AddDbContext<OrdersDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
    .UseSnakeCaseNamingConvention());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IInventoryGateway, InventoryGateway>();

// safe to retry: both calls are keyed by order id
builder.Services.AddGrpcClient<InventoryService.InventoryServiceClient>(client =>
        client.Address = new Uri(builder.Configuration["Services:Inventory"]!))
    .ConfigureChannel(channel => channel.ServiceConfig = new ServiceConfig
    {
        MethodConfigs =
        {
            new MethodConfig
            {
                Names = { MethodName.Default },
                RetryPolicy = new RetryPolicy
                {
                    MaxAttempts = 3,
                    InitialBackoff = TimeSpan.FromMilliseconds(100),
                    MaxBackoff = TimeSpan.FromSeconds(1),
                    BackoffMultiplier = 2,
                    RetryableStatusCodes = { StatusCode.Unavailable, StatusCode.DeadlineExceeded },
                },
            },
        },
    });

builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddIntegrationEventLog<OrdersDbContext>(builder.Configuration);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddDbContextCheck<OrdersDbContext>("postgres");

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await app.MigrateDbContextAsync<OrdersDbContext>();
}

app.UseExceptionHandler();
app.MapOpenApi();
app.MapOrders();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();