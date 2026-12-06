using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Designs.Queries.GetDesign;

public sealed record GetDesignQuery(
    Guid Id,
    bool IncludeUnpublished) : IRequest<DesignDto?>, ICachedRequest
{
    public string Prefix => CacheGroups.Designs;

    public string Key()
    {
        return $"item-shared-preview:{Id}:{IncludeUnpublished}";
    }
}
