using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Accessories.Queries.ListAccessories;

public sealed record ListAccessoriesQuery(
    ILazyRequest Page,
    ControllerType? Platform = null,
    string? Search = null,
    bool IncludeDisabled = false,
    Guid? AccountId = null) : IRequest<LazyResponseDTO<AccessoryDto>>, ICachedRequest
{
    public string Prefix => CacheGroups.Accessories;

    public bool ShouldCache => AccountId is null && string.IsNullOrWhiteSpace(Search);

    public string Key()
    {
        return $"list:{Platform}:{Page.Taken}:{Page.SectionSize}:{IncludeDisabled}";
    }
}
