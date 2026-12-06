using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Accessories.Queries.GetAccessory;

public sealed record GetAccessoryQuery(Guid Id) : IRequest<AccessoryDto?>, ICachedRequest
{
    public string Prefix => CacheGroups.Accessories;

    public string Key()
    {
        return $"item:{Id}";
    }
}
