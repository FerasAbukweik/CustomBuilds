namespace CustomBuilds.Application.Features.Carts.DTOs;

public sealed record AddedCartItemDto(Guid Key, int Qty, decimal Price);
