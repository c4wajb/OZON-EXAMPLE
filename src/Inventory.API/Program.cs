using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Warehouse.Inventory.API.Extensions;
using Warehouse.Inventory.API.Grpc;
using Warehouse.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddApplicationServices();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await app.MigrateDbContextAsync<InventoryContext>();
}

app.MapGrpcService<InventoryGrpcService>();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();
