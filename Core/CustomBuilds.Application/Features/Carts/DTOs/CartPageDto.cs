using CustomBuilds.Application.DTOs;

namespace CustomBuilds.Application.Features.Carts.DTOs;

public sealed record CartPageDto() : LazyResponseDTO<CartItemDto>(0, [])
{
    public decimal Subtotal { get; init; }
    public int ItemCount { get; init; }
    public int UnavailableCount { get; init; }
}
