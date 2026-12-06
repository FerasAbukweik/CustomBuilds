using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IAccessoryRepository : IRepository<Accessory>
{
    Task<LazyResponseDTO<AccessoryCatalogItem>> List(
        ILazyRequest page,
        ControllerType? platform = null,
        string? search = null,
        bool includeDisabled = false,
        Guid? accountId = null,
        CancellationToken ct = default);
}
