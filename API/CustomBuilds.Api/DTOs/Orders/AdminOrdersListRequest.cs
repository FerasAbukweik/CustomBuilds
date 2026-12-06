using CustomBuilds.Domain.Entities;
using System.ComponentModel.DataAnnotations;
using CustomBuilds.Api.DTOs.Pagination;

namespace CustomBuilds.Api.DTOs.Orders;

public sealed record AdminOrdersListRequest : LazyRequestDTO
{
    public Guid? AccountId { get; init; }
    public OrderStatus? Status { get; init; }
    public Guid? OrderId { get; init; }
    public DateOnly? FromDate { get; init; }

    [StringLength(150)]
    public string? Search { get; init; }
}
