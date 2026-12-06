using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Orders.Commands.PlaceOrder;

public sealed record PlaceOrderCommand(
    Guid AccountId,
    string Address,
    bool Express,
    CheckoutCartItem[] Items) : IRequest<OrderDto>, ICacheInvalidationRequest
{
    string[] ICacheInvalidationRequest.Groups => Items.Any(row => row.Item.DesignId.HasValue)
        ? [CacheGroups.OrderReports, CacheGroups.ControllerParts, CacheGroups.Designs]
        : [CacheGroups.OrderReports];
}
