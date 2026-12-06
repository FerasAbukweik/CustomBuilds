using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Features.ControllerParts;
using CustomBuilds.Application.Features.ControllerParts.Queries.GetCheckoutBuildQuote;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Application.Features.Carts.Commands.AddCartItem;

public sealed class AddCartItemCommandHandler(
    ICartRepository carts,
    IAccessoryRepository accessories,
    IMediator mediator) : IRequestHandler<AddCartItemCommand, AddedCartItemDto>
{
    public async Task<AddedCartItemDto> Handle(
        AddCartItemCommand request,
        CancellationToken ct = default)
    {
        if ((request.Platform is null) == (request.AccessoryId is null))
            throw new BusinessRuleException("Choose a controller or an accessory.");

        var (item, price) = request.Platform is { }
            ? await BuildController(request, ct)
            : await FindAccessory(request, ct);

        var cart = await GetOrCreateCart(request.AccountId, ct);
        var line = cart.AddItem(item);
        if (!ControllerBuildOptions.HasStock(line))
            throw new ConflictException("The requested quantity is unavailable.");

        return new(line.Id, line.Quantity, price);
    }

    private async Task<Cart> GetOrCreateCart(
        Guid accountId,
        CancellationToken ct = default)
    {
        if (await carts.FindByAccount(accountId, ct) is { } existing)
        {
            return existing;
        }

        var cart = new Cart(accountId);
        carts.Add(cart);
        return cart;
    }

    private async Task<(CartItem Item, decimal Price)> BuildController(
        AddCartItemCommand request,
        CancellationToken ct = default)
    {
        if (request.SelectedPartIds is not { Length: > 0 } selected || selected.Contains(Guid.Empty))
            throw new BusinessRuleException("Choose the controller's options.");

        var quote = await mediator.Send(new GetCheckoutBuildQuoteQuery(request.Platform!.Value, selected), ct);
        var design = ControllerDesign.CreateCartBuild(quote.Controller, quote.SelectedOptions);
        return (new CartItem(design, request.Quantity), quote.Price);
    }

    private async Task<(CartItem Item, decimal Price)> FindAccessory(
        AddCartItemCommand request,
        CancellationToken ct = default)
    {
        if (request.SelectedPartIds is { Length: > 0 })
            throw new BusinessRuleException("Invalid accessory configuration.");

        var accessory = await accessories.Find(request.AccessoryId!.Value, ct);
        if (accessory is not { Enabled: true })
            throw new NotFoundException("Accessory not found.");

        return (new CartItem(accessory, request.Quantity), accessory.Price);
    }
}
