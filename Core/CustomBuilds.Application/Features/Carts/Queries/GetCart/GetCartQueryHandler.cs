using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Carts.Queries.GetCart;

public sealed class GetCartQueryHandler(ICartRepository carts) : IRequestHandler<GetCartQuery, CartPageDto>
{
    public Task<CartPageDto> Handle(
        GetCartQuery request,
        CancellationToken ct = default)
    {
        return carts.ReadPage(request.AccountId, request.Page, request.Search?.Trim().ToLowerInvariant(), ct);
    }
}
