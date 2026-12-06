using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Designs.DTOs;

namespace CustomBuilds.Application.Features.Designs.Queries.GetDesign;

public sealed class GetDesignQueryHandler(IControllerDesignRepository designs)
    : IRequestHandler<GetDesignQuery, DesignDto?>
{
    public Task<DesignDto?> Handle(
        GetDesignQuery request,
        CancellationToken ct = default)
    {
        return designs.FindCatalogDesign(request.Id, request.IncludeUnpublished, ct);
    }
}
