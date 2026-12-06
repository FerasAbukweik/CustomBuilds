using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Carts.Commands.SetCartItemQuantity;

public sealed record SetCartItemQuantityCommand(
    Guid AccountId,
    Guid ItemId,
    int Quantity) : IRequest<Guid>;
