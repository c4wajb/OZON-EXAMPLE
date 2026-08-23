using Grpc.Core;
using Warehouse.Contracts.Inventory;
using Warehouse.Orders.Application;

namespace Warehouse.Orders.Infrastructure;

internal sealed class InventoryGateway(InventoryService.InventoryServiceClient client) : IInventoryGateway
{
    public async Task<ReservationOutcome> ReserveAsync(
        Guid orderId,
        string warehouseId,
        string sku,
        int quantity,
        CancellationToken cancellationToken)
    {
        var request = new ReserveRequest
        {
            OrderId = orderId.ToString(),
            WarehouseId = warehouseId,
            Sku = sku,
            Quantity = quantity,
        };

        try
        {
            var response = await client.ReserveAsync(request, cancellationToken: cancellationToken);
            return response.Reserved ? ReservationOutcome.Reserved : ReservationOutcome.InsufficientStock;
        }
        catch (RpcException exception) when (exception.StatusCode is StatusCode.NotFound)
        {
            return ReservationOutcome.UnknownSku;
        }
    }

    public async Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var request = new ReleaseRequest { OrderId = orderId.ToString() };
        await client.ReleaseAsync(request, cancellationToken: cancellationToken);
    }
}
