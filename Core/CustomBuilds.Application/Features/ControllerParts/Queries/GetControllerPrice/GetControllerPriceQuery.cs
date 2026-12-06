using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.GetControllerPrice;

public sealed record GetControllerPriceQuery(
    ControllerType Platform) : IRequest<ControllerPriceDto?>, ICachedRequest
{
    public string Prefix => CacheGroups.ControllerPrices;

    public string Key()
    {
        return $"v2:{Platform}";
    }
}
