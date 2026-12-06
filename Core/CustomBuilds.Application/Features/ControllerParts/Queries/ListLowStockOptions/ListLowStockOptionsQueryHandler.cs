using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListLowStockOptions;

public sealed class ListLowStockOptionsQueryHandler(IControllerPartRepository parts) : IRequestHandler<ListLowStockOptionsQuery, LazyResponseDTO<LowStockOptionDTO>>
{
    public Task<LazyResponseDTO<LowStockOptionDTO>> Handle(
        ListLowStockOptionsQuery request,
        CancellationToken ct = default)
    {
        return parts.ListLowStockOptions(ct);
    }
}
