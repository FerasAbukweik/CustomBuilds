using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.GetOrder;

public sealed record GetOrderQuery(
    Guid Id,
    Guid AccountId) : IRequest<OrderDto?>;
