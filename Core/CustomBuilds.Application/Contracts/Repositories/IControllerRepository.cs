using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Features.ControllerParts.DTOs;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IControllerRepository
{
    Task<ControllerPriceDto?> FindPrice(ControllerType platform, CancellationToken ct = default);
    Task<ControllerPriceDto[]> ListPrices(CancellationToken ct = default);
    Task<ControllerType?> FindType(Guid id, CancellationToken ct = default);
    Task<Controller?> FindForUpdate(ControllerType platform, CancellationToken ct = default);
}
