using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;

namespace CustomBuilds.Application.Features.Designs.Queries.ListDesigns;

public sealed class ListDesignsQueryHandler(IControllerDesignRepository designs)
    : IRequestHandler<ListDesignsQuery, LazyResponseDTO<DesignDto>>
{
    public Task<LazyResponseDTO<DesignDto>> Handle(
        ListDesignsQuery request,
        CancellationToken ct = default)
    {
        return designs.ListCatalog(request.Page, request.Platform, request.Admin, request.Search?.Trim().ToLowerInvariant(), ct);
    }
}
