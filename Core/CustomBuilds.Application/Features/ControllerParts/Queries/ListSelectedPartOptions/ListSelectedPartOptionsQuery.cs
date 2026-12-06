using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListSelectedPartOptions;

public sealed record ListSelectedPartOptionsQuery(
    Guid DesignId,
    bool IsAdmin) : IRequest<PartOptionDto[]?>, ICachedRequest
{
    public string Prefix => CacheGroups.Designs;

    public string Key()
    {
        return $"options:{DesignId}:{IsAdmin}";
    }
}
