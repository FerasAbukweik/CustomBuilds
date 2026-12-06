using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IControllerDesignRepository : IRepository<ControllerDesign>
{
    Task<LazyResponseDTO<DesignDto>> ListCatalog(
        ILazyRequest page,
        ControllerType? platform,
        bool admin,
        string? search = null,
        CancellationToken ct = default);

    Task<DesignDto?> FindCatalogDesign(
        Guid id,
        bool includeUnpublished,
        CancellationToken ct = default);

    Task<PartOptionDto[]?> ListSelectedPartOptions(
        Guid designId,
        bool isAdmin,
        CancellationToken ct = default);

    Task LockPublish(CancellationToken ct = default);

    Task<DesignPublishData?> ReadPublishData(
        ControllerType controllerType,
        Guid[] references,
        CancellationToken ct = default);

    Task<DesignEditData?> FindForEdit(Guid id, CancellationToken ct = default);
}
