using CustomBuilds.Application.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListAdminOrders;

public sealed record ListAdminOrdersQuery(ILazyRequest Page) : IRequest<LazyResponseDTO<OrderDto>>
{
    public Guid? AccountId { get; init; }
    public OrderStatus? Status { get; init; }
    public Guid? OrderId { get; init; }
    public DateOnly? FromDate { get; init; }
    public string? Search { get; init; }
}
