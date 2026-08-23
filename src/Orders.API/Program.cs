using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Warehouse.Orders.API.Apis;
using Warehouse.Orders.API.Extensions;
using Warehouse.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddApplicationServices();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await app.MigrateDbContextAsync<OrdersContext>();
}

app.UseExceptionHandler();
app.MapOpenApi();
app.MapOrdersApi();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();

public partial class Program;
