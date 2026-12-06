using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListPartOptions;

public sealed record ListPartOptionsQuery(
    Guid PartId,
    ILazyRequest Page,
    bool IncludeHidden = false,
    int? Position = null) : IRequest<LazyResponseDTO<PartOptionDto>>, ICachedRequest
{
    public string Prefix => CacheGroups.ControllerParts;

    public string Key()
    {
        return $"options:{PartId}:{Page.Taken}:{Page.SectionSize}:{IncludeHidden}:{Position}";
    }
}
