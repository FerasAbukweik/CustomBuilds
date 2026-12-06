using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface ICartRepository : IRepository<Cart>
{
    Task<Cart?> FindCart(
        Guid accountId,
        Guid itemId,
        CancellationToken ct = default);

    Task<Cart?> FindByAccount(
        Guid accountId,
        CancellationToken ct = default);

    Task<CartPageDto> ReadPage(
        Guid accountId,
        ILazyRequest page,
        string? search = null,
        CancellationToken ct = default);

    Task<CheckoutCartItem[]> ListForCheckout(
        Guid accountId,
        CancellationToken ct = default);
}
