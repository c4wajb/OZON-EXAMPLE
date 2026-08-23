using Warehouse.Orders.API.Application.Commands;

namespace Warehouse.Orders.API.Application.Validations;

public class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(command => command.WarehouseId).NotEmpty().WithMessage("Warehouse id is required.");
        RuleFor(command => command.Sku).NotEmpty().WithMessage("SKU is required.");
        RuleFor(command => command.Quantity).GreaterThan(0).WithMessage("Quantity must be positive.");
    }
}
