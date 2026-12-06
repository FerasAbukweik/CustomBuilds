using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.GetControllerPrice;

public sealed record ListControllersQuery : IRequest<ControllerPriceDto[]>, ICachedRequest
{
    public string Prefix => CacheGroups.ControllerPrices;

    public string Key()
    {
        return "list";
    }
}
