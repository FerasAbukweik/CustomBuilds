using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListSelectedPartOptions;

public sealed class ListSelectedPartOptionsQueryHandler(IControllerDesignRepository designs) : IRequestHandler<ListSelectedPartOptionsQuery, PartOptionDto[]?>
{
    public Task<PartOptionDto[]?> Handle(
        ListSelectedPartOptionsQuery request,
        CancellationToken ct = default)
    {
        return designs.ListSelectedPartOptions(request.DesignId, request.IsAdmin, ct);
    }
}
