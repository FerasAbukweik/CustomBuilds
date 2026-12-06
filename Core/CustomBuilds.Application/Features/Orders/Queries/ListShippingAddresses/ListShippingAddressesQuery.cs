using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListShippingAddresses;

public sealed record ListShippingAddressesQuery(
    Guid AccountId,
    ILazyRequest Page) : IRequest<LazyResponseDTO<ShippingAddressDto>>;
