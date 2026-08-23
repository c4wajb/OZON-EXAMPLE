using Microsoft.AspNetCore.Mvc;
using Warehouse.Orders.Application;
using Warehouse.Orders.Domain;
using Warehouse.ServiceDefaults;

namespace Warehouse.Orders.Api;

internal static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrders(this IEndpointRouteBuilder builder)
    {
        var orders = builder.MapGroup("/orders");

        orders.MapPost("/", PlaceAsync)
            .WithSummary("Reserves stock and places an order.");

        orders.MapGet("/{id:guid}", GetAsync)
            .WithSummary("Returns a single order.");

        orders.MapPost("/{id:guid}/cancel", CancelAsync)
            .WithSummary("Cancels an order and releases its reservation.");

        return builder;
    }

    private static async Task<IResult> PlaceAsync(
        PlaceOrderRequest request,
        OrderService orders,
        CancellationToken cancellationToken)
    {
        if (Validate(request) is { Count: > 0 } failures)
        {
            return Results.ValidationProblem(failures);
        }

        var result = await orders.PlaceAsync(request.WarehouseId, request.Sku, request.Quantity, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/orders/{result.Value.Id}", OrderResponse.From(result.Value))
            : Failure(result.Error);
    }

    private static async Task<IResult> GetAsync(Guid id, OrderService orders, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(id, cancellationToken);

        return order is null
            ? Failure(OrderErrors.NotFound)
            : Results.Ok(OrderResponse.From(order));
    }

    private static async Task<IResult> CancelAsync(Guid id, OrderService orders, CancellationToken cancellationToken)
    {
        var result = await orders.CancelAsync(id, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(OrderResponse.From(result.Value))
            : Failure(result.Error);
    }

    private static Dictionary<string, string[]> Validate(PlaceOrderRequest request)
    {
        var failures = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.WarehouseId))
        {
            failures[nameof(request.WarehouseId)] = ["Warehouse id is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Sku))
        {
            failures[nameof(request.Sku)] = ["SKU is required."];
        }

        if (request.Quantity <= 0)
        {
            failures[nameof(request.Quantity)] = ["Quantity must be positive."];
        }

        return failures;
    }

    private static IResult Failure(Error error) => Results.Problem(new ProblemDetails
    {
        Title = error.Message,
        Status = StatusFor(error),
        Extensions = { ["code"] = error.Code },
    });

    private static int StatusFor(Error error)
    {
        if (error == OrderErrors.NotFound || error == OrderErrors.UnknownSku)
        {
            return StatusCodes.Status404NotFound;
        }

        if (error == OrderErrors.AlreadyCancelled || error == OrderErrors.InsufficientStock)
        {
            return StatusCodes.Status409Conflict;
        }

        return StatusCodes.Status500InternalServerError;
    }
}

internal sealed record PlaceOrderRequest(string WarehouseId, string Sku, int Quantity);

internal sealed record OrderResponse(
    Guid Id,
    string WarehouseId,
    string Sku,
    int Quantity,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt)
{
    public static OrderResponse From(Order order) => new(
        order.Id,
        order.WarehouseId,
        order.Sku,
        order.Quantity,
        order.Status.ToString(),
        order.CreatedAt,
        order.CancelledAt);
}
