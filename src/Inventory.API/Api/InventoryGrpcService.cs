using Grpc.Core;
using Warehouse.Contracts.Inventory;
using Warehouse.Inventory.Application;

namespace Warehouse.Inventory.Api;

internal sealed class InventoryGrpcService(StockService stock) : InventoryService.InventoryServiceBase
{
    public override async Task<GetStockResponse> GetStock(GetStockRequest request, ServerCallContext context)
    {
        var snapshot = await stock.GetStockAsync(request.WarehouseId, request.Sku, context.CancellationToken)
            ?? throw new RpcException(new Status(
                StatusCode.NotFound,
                $"SKU '{request.Sku}' is not stocked in '{request.WarehouseId}'."));

        return new GetStockResponse
        {
            WarehouseId = snapshot.WarehouseId,
            Sku = snapshot.Sku,
            Available = snapshot.Available,
            Reserved = snapshot.Reserved,
        };
    }

    public override async Task<ReserveResponse> Reserve(ReserveRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.OrderId, out var orderId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "order_id must be a GUID."));
        }

        if (request.Quantity <= 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "quantity must be positive."));
        }

        var result = await stock.ReserveAsync(
            orderId,
            request.WarehouseId,
            request.Sku,
            request.Quantity,
            context.CancellationToken);

        if (result.Status is ReserveStatus.UnknownSku)
        {
            throw new RpcException(new Status(
                StatusCode.NotFound,
                $"SKU '{request.Sku}' is not stocked in '{request.WarehouseId}'."));
        }

        // out of stock is a normal answer, not an RPC error
        return new ReserveResponse
        {
            Reserved = result.Status is ReserveStatus.Reserved,
            Available = result.Available,
        };
    }

    public override async Task<ReleaseResponse> Release(ReleaseRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.OrderId, out var orderId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "order_id must be a GUID."));
        }

        var released = await stock.ReleaseAsync(orderId, context.CancellationToken);
        return new ReleaseResponse { Released = released };
    }
}
