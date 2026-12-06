using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListShippingAddresses;

public sealed class ListShippingAddressesQueryHandler(IOrderRepository orders)
    : IRequestHandler<ListShippingAddressesQuery, LazyResponseDTO<ShippingAddressDto>>
{
    public Task<LazyResponseDTO<ShippingAddressDto>> Handle(
        ListShippingAddressesQuery request,
        CancellationToken ct = default)
    {
        return orders.ListShippingAddresses(request.AccountId, request.Page, ct);
    }
}
