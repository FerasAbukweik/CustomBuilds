using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Commands.CheckoutCart;

public sealed record CheckoutCartCommand(
    Guid AccountId,
    string Address,
    bool Express) : IRequest<OrderDto>;
