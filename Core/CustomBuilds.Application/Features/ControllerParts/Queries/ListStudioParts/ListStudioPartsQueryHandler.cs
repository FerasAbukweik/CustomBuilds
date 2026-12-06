using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListStudioParts;

public sealed class ListStudioPartsQueryHandler(IControllerPartRepository parts) : IRequestHandler<ListStudioPartsQuery, PartInventoryDto[]>
{
    public Task<PartInventoryDto[]> Handle(
        ListStudioPartsQuery request,
        CancellationToken ct = default)
    {
        return parts.ListStudioParts(request.Platform, request.IsAdmin, ct);
    }
}
