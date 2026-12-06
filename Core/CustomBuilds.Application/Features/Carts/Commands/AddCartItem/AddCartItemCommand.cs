using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Carts.Commands.AddCartItem;

public sealed record AddCartItemCommand(
    Guid AccountId,
    ControllerType? Platform,
    Guid[]? SelectedPartIds,
    Guid? AccessoryId,
    int Quantity) : IRequest<AddedCartItemDto>;
