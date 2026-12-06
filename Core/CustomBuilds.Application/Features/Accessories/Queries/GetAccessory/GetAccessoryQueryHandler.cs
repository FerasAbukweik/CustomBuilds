using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accessories.Queries.GetAccessory;

public sealed class GetAccessoryQueryHandler(IAccessoryRepository repository)
    : IRequestHandler<GetAccessoryQuery, AccessoryDto?>
{
    public async Task<AccessoryDto?> Handle(
        GetAccessoryQuery request,
        CancellationToken ct = default)
    {
        var matches = await repository.FilterAsync(item => item.Enabled
            && item.Id == request.Id,
            includes: [item => item.ProductImage, item => item.Category], ct: ct);
        return matches.SingleOrDefault()?.ToDto();
    }
}
