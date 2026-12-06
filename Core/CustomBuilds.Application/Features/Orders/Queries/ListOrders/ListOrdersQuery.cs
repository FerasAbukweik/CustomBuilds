using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListOrders;

public sealed record ListOrdersQuery(
    Guid AccountId,
    ILazyRequest Page,
    string? Search = null) : IRequest<LazyResponseDTO<OrderDto>>;
