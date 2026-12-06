using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListLowStockOptions;

public sealed record ListLowStockOptionsQuery() : IRequest<LazyResponseDTO<LowStockOptionDTO>>, ICachedRequest
{
    public string Prefix => CacheGroups.ControllerParts;

    public string Key()
    {
        return "low-stock";
    }
}
