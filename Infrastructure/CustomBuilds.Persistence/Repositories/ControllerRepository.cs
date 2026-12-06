using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public sealed class ControllerRepository(ApplicationDbContext db) : IControllerRepository
{
    public Task<ControllerPriceDto?> FindPrice(ControllerType platform, CancellationToken ct = default)
    {
        return db.Controllers.Where(controller => controller.Type == platform)
            .Select(controller => new ControllerPriceDto(controller.Id, controller.Type, controller.BasePrice, controller.Version))
            .SingleOrDefaultAsync(ct);
    }

    public Task<ControllerPriceDto[]> ListPrices(CancellationToken ct = default)
    {
        return db.Controllers.OrderBy(controller => controller.Type)
            .Select(controller => new ControllerPriceDto(controller.Id, controller.Type, controller.BasePrice, controller.Version))
            .ToArrayAsync(ct);
    }

    public Task<ControllerType?> FindType(Guid id, CancellationToken ct = default)
    {
        return db.Controllers.Where(controller => controller.Id == id)
            .Select(controller => (ControllerType?)controller.Type).SingleOrDefaultAsync(ct);
    }

    public Task<Controller?> FindForUpdate(ControllerType platform, CancellationToken ct = default)
    {
        return db.Controllers.SingleOrDefaultAsync(controller => controller.Type == platform, ct);
    }
}
