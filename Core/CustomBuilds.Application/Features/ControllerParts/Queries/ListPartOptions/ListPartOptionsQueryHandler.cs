using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.Queries.ListPartOptions;

public sealed class ListPartOptionsQueryHandler(IRepository<PartOption> options)
    : IRequestHandler<ListPartOptionsQuery, LazyResponseDTO<PartOptionDto>>
{
    public async Task<LazyResponseDTO<PartOptionDto>> Handle(
        ListPartOptionsQuery request,
        CancellationToken ct = default)
    {
        var page = await options.LazyFetchAsync(request.Page,
            option => option.PartId == request.PartId && (request.IncludeHidden || option.Visible)
                && (request.Position == null || option.Position == request.Position),
            option => option.Position, includes: [option => option.ThumbnailImage, option => option.FrontImage, option => option.RearImage], thenBy: [option => option.Id], ct: ct);
        return new(page.TotalCount, page.Data.Select(option => option.ToDto()).ToArray());
    }
}
