using Grpc.Core;
using Grpc.Net.Client.Configuration;
using Warehouse.EventBus.Kafka;
using Warehouse.Orders.API.Application.Behaviors;
using Warehouse.Orders.API.Application.Queries;
using Warehouse.Orders.API.Application.Validations;
using Warehouse.Orders.API.Infrastructure.Services;
using Warehouse.Orders.Infrastructure.Repositories;
using Warehouse.ServiceDefaults;
using InventoryGrpcClient = Warehouse.Inventory.Grpc.InventoryService.InventoryServiceClient;

namespace Warehouse.Orders.API.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.AddObservability("warehouse-orders");

        builder.Services.AddDbContext<OrdersContext>(options => options
            .UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
            .UseSnakeCaseNamingConvention());

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IOrderRepository, OrderRepository>();
        builder.Services.AddScoped<IOrderQueries, OrderQueries>();
        builder.Services.AddScoped<IOrdersIntegrationEventService, OrdersIntegrationEventService>();

        builder.Services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssemblyContaining<Program>();
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidatorBehavior<,>));
            configuration.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });

        builder.Services.AddValidatorsFromAssemblyContaining<PlaceOrderCommandValidator>();

        builder.Services.AddScoped<IInventoryService, InventoryService>();
        builder.AddInventoryGrpcClient();

        builder.Services.AddKafkaEventBus(builder.Configuration);
        builder.Services.AddIntegrationEventLog<OrdersContext>(builder.Configuration);

        builder.Services.AddOpenApi();
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrdersContext>("postgres");
    }

    private static void AddInventoryGrpcClient(this IHostApplicationBuilder builder)
    {
        // safe to retry: both calls are keyed by order id
        var retry = new MethodConfig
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
        };

        builder.Services
            .AddGrpcClient<InventoryGrpcClient>(client =>
                client.Address = new Uri(builder.Configuration["Services:Inventory"]!))
            .ConfigureChannel(channel => channel.ServiceConfig = new ServiceConfig { MethodConfigs = { retry } });
    }
}
