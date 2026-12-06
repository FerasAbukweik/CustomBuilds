using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Commands.DisableShippingAddress;

public sealed record DisableShippingAddressCommand(Guid AccountId, Guid AddressId) : IRequest<bool>;
