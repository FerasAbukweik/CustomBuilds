using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public sealed class ControllerDesignRepository(ApplicationDbContext db)
    : Repository<ControllerDesign>(db), IControllerDesignRepository
{
    public async Task<LazyResponseDTO<DesignDto>> ListCatalog(
        ILazyRequest page,
        ControllerType? platform,
        bool admin,
        string? search = null,
        CancellationToken ct = default)
    {
        var designs = Context.Designs.Where(design => !design.IsCartBuild && (admin || design.Published)
                && (platform == null || design.Controller.Type == platform)
                && (string.IsNullOrEmpty(search) || design.Name.ToLower().Contains(search)
                    || design.Description.ToLower().Contains(search)))
            .OrderByDescending(design => Context.SelectedDesigns.Any(row => row.DesignId == design.Id))
            .ThenBy(design => design.Controller.Type).ThenBy(design => design.Position)
            .ThenBy(design => design.Id);
        var result = await Project(designs).ReadPageAsync(page, ct);

        return new LazyResponseDTO<DesignDto>(result.TotalCount, result.Data.Select(design => design.ToDto()).ToArray());
    }

    public async Task<DesignDto?> FindCatalogDesign(
        Guid id,
        bool includeUnpublished,
        CancellationToken ct = default)
    {
        var design = await Project(Context.Designs.Where(design => design.Id == id && !design.IsCartBuild
                && (includeUnpublished || design.Published)))
            .SingleOrDefaultAsync(ct);

        return design?.ToDto();
    }

    public Task<PartOptionDto[]?> ListSelectedPartOptions(
        Guid designId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        return Context.Designs.AsNoTracking().AsSingleQuery()
            .Where(design => design.Id == designId && !design.IsCartBuild && (isAdmin || design.Published))
            .Select(design => design.PartOptions
                .Where(option => isAdmin || option.Visible)
                .Select(option => new PartOptionDto(option.Id, option.Name, option.Price, option.Stock,
                    option.Visible, option.Color, option.ThumbnailImage == null ? "" : option.ThumbnailImage.Url,
                    option.Position, option.FrontImage == null ? null : option.FrontImage.Url,
                    option.RearImage == null ? null : option.RearImage.Url)).ToArray())
            .SingleOrDefaultAsync(ct);
    }

    private IQueryable<DesignListRow> Project(IQueryable<ControllerDesign> query)
    {
        return query.AsNoTracking().AsSingleQuery()
            .Select(design => new DesignListRow(design.Id, design.Controller.Type, design.Name, design.Description,
                design.Published, design.Version,
                Context.SelectedDesigns.Any(row => row.DesignId == design.Id),
                design.PartOptions.Select(option => new DesignOptionRow(
                    new ControllerPreviewOptionDto(option.Id, option.Part.Name, option.Position,
                        option.FrontImage == null ? null : option.FrontImage.Url,
                        option.RearImage == null ? null : option.RearImage.Url),
                    option.Price, option.Visible && option.Stock > 0)).ToArray(),
                design.Controller.BasePrice,
                Context.ControllerParts.Count(part => part.ControllerType == design.Controller.Type && part.DefaultOptionId != null)));
    }

    public async Task LockPublish(CancellationToken ct = default)
    {
        // Serialize concurrent publishes until the transaction commits without changing the controller row.
        await Context.Controllers.OrderBy(controller => controller.Type).Take(1)
            .ExecuteUpdateAsync(update => update.SetProperty(controller => controller.Version, controller => controller.Version), ct);
    }

    public Task<DesignPublishData?> ReadPublishData(
        ControllerType controllerType,
        Guid[] references,
        CancellationToken ct = default)
    {
        var parts = Context.ControllerParts.Where(part => part.ControllerType == controllerType && part.DefaultOptionId != null);
        return Context.Controllers.Where(controller => controller.Type == controllerType)
            .Select(controller => new DesignPublishData(
                controller.Id,
                parts.Count(),
                Context.PartOptions.IgnoreAutoIncludes().Include(option => option.Part)
                    .Include(option => option.FrontImage).Include(option => option.RearImage)
                    .Where(option => option.Part.ControllerType == controller.Type && option.Part.DefaultOptionId != null && references.Contains(option.Id)).ToArray(),
                controller.BasePrice,
                Context.Designs.Where(design => design.ControllerId == controller.Id && !design.IsCartBuild)
                    .Max(design => (int?)design.Position))).SingleOrDefaultAsync(ct);
    }

    public Task<DesignEditData?> FindForEdit(Guid id, CancellationToken ct = default)
    {
        return Context.Designs.Where(design => design.Id == id && !design.IsCartBuild)
            .Select(design => new DesignEditData(design, Context.SelectedDesigns.FirstOrDefault(entry => entry.DesignId == design.Id)))
            .SingleOrDefaultAsync(ct);
    }
}
