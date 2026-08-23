using Microsoft.AspNetCore.Mvc;
using Warehouse.Orders.API.Application.Commands;
using Warehouse.Orders.API.Application.Queries;

namespace Warehouse.Orders.API.Apis;

public static class OrdersApi
{
    public static IEndpointRouteBuilder MapOrdersApi(this IEndpointRouteBuilder builder)
    {
        var api = builder.MapGroup("/orders");

        api.MapPost("/", PlaceOrderAsync).WithSummary("Reserves stock and places an order.");
        api.MapGet("/{id:guid}", GetOrderAsync).WithSummary("Returns a single order.");
        api.MapPost("/{id:guid}/cancel", CancelOrderAsync).WithSummary("Cancels an order and releases its reservation.");

        return builder;
    }

    private static async Task<IResult> PlaceOrderAsync(
        PlaceOrderCommand command,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Results.Created($"/orders/{result.Value.Id}", result.Value)
            : Failure(result.Error);
    }

    private static async Task<IResult> GetOrderAsync(
        Guid id,
        IOrderQueries queries,
        CancellationToken cancellationToken)
    {
        var order = await queries.GetOrderAsync(id, cancellationToken);

        return order is null ? Failure(OrderErrors.NotFound) : Results.Ok(order);
    }

    private static async Task<IResult> CancelOrderAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CancelOrderCommand(id), cancellationToken);

        return result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error);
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
