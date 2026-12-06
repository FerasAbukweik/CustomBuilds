using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Commands.DisableShippingAddress;

public sealed class DisableShippingAddressCommandHandler(IOrderRepository orders)
    : IRequestHandler<DisableShippingAddressCommand, bool>
{
    public Task<bool> Handle(DisableShippingAddressCommand request, CancellationToken ct = default)
    {
        return orders.DisableAddress(request.AccountId, request.AddressId, ct);
    }
}
