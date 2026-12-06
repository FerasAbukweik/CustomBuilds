using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Features.ControllerParts.DTOs;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.GetControllerPrice;

public sealed class GetControllerPriceQueryHandler(IControllerRepository controllers)
    : IRequestHandler<GetControllerPriceQuery, ControllerPriceDto?>
{
    public Task<ControllerPriceDto?> Handle(
        GetControllerPriceQuery request,
        CancellationToken ct = default)
    {
        return controllers.FindPrice(request.Platform, ct);
    }
}
