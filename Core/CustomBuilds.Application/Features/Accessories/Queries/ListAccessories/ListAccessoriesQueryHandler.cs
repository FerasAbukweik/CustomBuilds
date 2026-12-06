using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accessories.Queries.ListAccessories;

public sealed class ListAccessoriesQueryHandler(IAccessoryRepository repository)
    : IRequestHandler<ListAccessoriesQuery, LazyResponseDTO<AccessoryDto>>
{
    public async Task<LazyResponseDTO<AccessoryDto>> Handle(
        ListAccessoriesQuery request,
        CancellationToken ct = default)
    {
        var records = await repository.List(request.Page, request.Platform, request.Search?.Trim().ToLowerInvariant(), request.IncludeDisabled, request.AccountId, ct);
        return new(records.TotalCount, records.Data.Select(item => item.Accessory.ToDto(item.InCartQty)).ToArray());
    }
}
