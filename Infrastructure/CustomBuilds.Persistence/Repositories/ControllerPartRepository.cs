using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public sealed class ControllerPartRepository(ApplicationDbContext db)
    : Repository<ControllerPart>(db), IControllerPartRepository
{
    public Task<ControllerPart?> FindForEdit(
        Guid partId,
        Guid? optionId,
        CancellationToken ct = default)
    {
        var lastPosition = Context.PartOptions.Where(option => option.PartId == partId)
            .OrderByDescending(option => option.Position).Select(option => option.Position).Take(1);
        var parts = Context.ControllerParts.IgnoreAutoIncludes().Where(part => part.Id == partId);
        // Adding an option needs the last position. Editing needs only the option being changed.
        parts = optionId is null
            ? parts.Include(part => part.Options.Where(option => lastPosition.Contains(option.Position)))
            : parts.Include(part => part.Options.Where(option => option.Id == optionId))
                .ThenInclude(option => option.ThumbnailImage);

        return parts.SingleOrDefaultAsync(ct);
    }

    public Task<ControllerSelectionDto?> ListSelections(
        ControllerType controllerType,
        Guid[] optionIds,
        CancellationToken ct = default)
    {
        return Context.Controllers.IgnoreAutoIncludes().Where(controller => controller.Type == controllerType)
            .Select(controller => new ControllerSelectionDto(controller,
                Context.ControllerParts.Where(part => part.ControllerType == controller.Type && part.DefaultOptionId != null)
                    .Include(part => part.Options.Where(option => optionIds.Contains(option.Id)))
                    .OrderBy(part => part.DisplayOrder).ThenBy(part => part.Name).ToArray()))
            .AsSingleQuery().SingleOrDefaultAsync(ct);
    }

    public Task<PartInventoryDto[]> ListStudioParts(
        ControllerType platform,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var keyPrefix = (int)platform + ":";
        return Context.ControllerParts.AsNoTracking()
            .Where(part => part.ControllerType == platform && (isAdmin || part.DefaultOptionId != null))
            .OrderBy(part => part.DisplayOrder).ThenBy(part => part.Name)
            .Select(part => new PartInventoryDto(part.Id, keyPrefix + part.Name, part.Version,
                part.Options.Where(option => (isAdmin || option.Visible)
                        && (option.Id == option.Part.DefaultOptionId || option.Position == 0
                            || (option.Part.Name == "Thumbstick base" && option.Position == 1)))
                    .OrderBy(option => option.Position)
                    .Select(option => new PartOptionDto(option.Id, option.Name, option.Price, option.Stock,
                        option.Visible, option.Color, option.ThumbnailImage == null ? "" : option.ThumbnailImage.Url,
                        option.Position, option.FrontImage == null ? null : option.FrontImage.Url,
                        option.RearImage == null ? null : option.RearImage.Url)).ToArray(),
                part.DisplayOrder, part.DefaultOptionId, part.ControllerSide))
            .ToArrayAsync(ct);
    }

    public async Task<LazyResponseDTO<LowStockOptionDTO>> ListLowStockOptions(
        CancellationToken ct = default)
    {
        var query = Context.PartOptions.Where(option => option.Visible && option.Stock <= 5);
        var data = await query.OrderBy(option => option.Stock).ThenBy(option => option.PartId).ThenBy(option => option.Id)
            .Take(3).Select(option => new { Option = new LowStockOptionDTO(option.Name, option.Stock), Total = query.Count() }).ToArrayAsync(ct);

        return new(data.FirstOrDefault()?.Total ?? 0, data.Select(row => row.Option).ToArray());
    }
}
