using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IControllerPartRepository : IRepository<ControllerPart>
{
    Task<ControllerPart?> FindForEdit(
        Guid partId,
        Guid? optionId,
        CancellationToken ct = default);

    Task<ControllerSelectionDto?> ListSelections(
        ControllerType controllerType,
        Guid[] optionIds,
        CancellationToken ct = default);

    Task<PartInventoryDto[]> ListStudioParts(
        ControllerType platform,
        bool isAdmin,
        CancellationToken ct = default);

    Task<LazyResponseDTO<LowStockOptionDTO>> ListLowStockOptions(
        CancellationToken ct = default);
}
