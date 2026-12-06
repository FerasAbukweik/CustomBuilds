using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Carts.Queries.GetCart;

public sealed record GetCartQuery(
    Guid AccountId,
    ILazyRequest Page,
    string? Search = null) : IRequest<CartPageDto>;
