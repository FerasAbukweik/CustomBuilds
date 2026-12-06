using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Features.ControllerParts;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Carts.Commands.SetCartItemQuantity;

public sealed class SetCartItemQuantityCommandHandler(
    ICartRepository carts,
    IControllerDesignRepository designs) : IRequestHandler<SetCartItemQuantityCommand, Guid>
{
    public async Task<Guid> Handle(
        SetCartItemQuantityCommand request,
        CancellationToken ct = default)
    {
        var cart = await carts.FindCart(request.AccountId, request.ItemId, ct);
        if (cart is null || cart.Items.Find(row => row.Id == request.ItemId) is not { } item)
        {
            throw new NotFoundException("Cart item not found.");
        }

        if (request.Quantity == 0)
        {
            cart.RemoveItem(item);
            if (item.Design is { IsCartBuild: true } design)
            {
                await designs.DeleteAsync(design.Id, ct);
            }
        }
        else
        {
            var increasing = request.Quantity > item.Quantity;

            item.SetQuantity(request.Quantity);
            if (increasing && !ControllerBuildOptions.HasStock(item))
            {
                throw new ConflictException("The requested quantity is unavailable.");
            }

            cart.MarkUpdated();
        }

        return item.Id;
    }
}
