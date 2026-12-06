using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListStudioParts;

public sealed record ListStudioPartsQuery(
    ControllerType Platform,
    bool IsAdmin) : IRequest<PartInventoryDto[]>, ICachedRequest
{
    public string Prefix => CacheGroups.ControllerParts;

    public string Key()
    {
        return $"studio-parts:v2:{Platform}:{IsAdmin}";
    }
}
