using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.GetControllerPrice;

public sealed class ListControllersQueryHandler(IControllerRepository controllers)
    : IRequestHandler<ListControllersQuery, ControllerPriceDto[]>
{
    public Task<ControllerPriceDto[]> Handle(ListControllersQuery request, CancellationToken ct = default)
    {
        return controllers.ListPrices(ct);
    }
}
