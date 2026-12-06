using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Carts.DTOs;

public sealed record CheckoutCartItem(CartItem Item, int RequiredPartCount);
