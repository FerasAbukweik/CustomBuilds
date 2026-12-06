using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.Commands.PlaceOrder;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Application.Features.Orders.Commands.CheckoutCart;

public sealed class CheckoutCartCommandHandler(
    ICartRepository carts,
    IMediator mediator) : IRequestHandler<CheckoutCartCommand, OrderDto>
{
    public async Task<OrderDto> Handle(
        CheckoutCartCommand request,
        CancellationToken ct = default)
    {
        var items = await carts.ListForCheckout(request.AccountId, ct);
        if (items.Length == 0)
        {
            throw new BusinessRuleException("Your cart is empty.");
        }

        var order = await mediator.Send(new PlaceOrderCommand(request.AccountId, request.Address, request.Express, items), ct);
        items[0].Item.Cart.Clear();

        return order;
    }
}
