using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Designs.Queries.ListDesigns;

public sealed record ListDesignsQuery(
    ILazyRequest Page,
    ControllerType? Platform,
    bool Admin,
    string? Search = null) : IRequest<LazyResponseDTO<DesignDto>>, ICachedRequest
{
    public string Prefix => CacheGroups.Designs;

    public bool ShouldCache => string.IsNullOrWhiteSpace(Search);

    public string Key()
    {
        return $"list-shared-preview:{Platform}:{Page.Taken}:{Page.SectionSize}:{Admin}";
    }
}
