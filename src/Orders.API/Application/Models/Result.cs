namespace Warehouse.Orders.API.Application.Models;

public readonly record struct Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);
}

public readonly record struct Result<T>
{
    private readonly T? _value;

    private Result(T? value, Error error, bool isSuccess)
    {
        _value = value;
        Error = error;
        IsSuccess = isSuccess;
    }

    public bool IsSuccess { get; }

    public Error Error { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Result failed with '{Error.Code}' and carries no value.");

    public static Result<T> Ok(T value) => new(value, Error.None, isSuccess: true);

    public static Result<T> Fail(Error error) => new(default, error, isSuccess: false);
}
