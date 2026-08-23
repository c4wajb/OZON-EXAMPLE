using Microsoft.AspNetCore.Diagnostics;

namespace Warehouse.Orders.API.Extensions;

// ValidatorBehavior throws; without this the pipeline would turn a bad request into a 500.
public sealed class ValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validation)
        {
            return false;
        }

        var errors = validation.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray());

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        await httpContext.Response.WriteAsJsonAsync(
            new HttpValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest },
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }
}
