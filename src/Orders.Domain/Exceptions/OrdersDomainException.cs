namespace Warehouse.Orders.Domain.Exceptions;

public class OrdersDomainException : Exception
{
    public OrdersDomainException()
    {
    }

    public OrdersDomainException(string message)
        : base(message)
    {
    }

    public OrdersDomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
