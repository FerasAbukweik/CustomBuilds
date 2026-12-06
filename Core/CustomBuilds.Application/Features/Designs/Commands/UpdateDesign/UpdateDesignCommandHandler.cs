using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Exceptions;

namespace CustomBuilds.Application.Features.Designs.Commands.UpdateDesign;

public sealed class UpdateDesignCommandHandler(
    IControllerDesignRepository designCatalog,
    ISelectedDesignRepository selectedDesigns)
    : IRequestHandler<UpdateDesignCommand, Guid>
{
    public async Task<Guid> Handle(
        UpdateDesignCommand request,
        CancellationToken ct = default)
    {
        var row = await designCatalog.FindForEdit(request.Id, ct);
        if (row is null)
            throw new NotFoundException("Design not found.");

        var design = row.Design;
        if (design.Version != request.Version)
            throw new ConflictException("The design changed. Reload the page before editing.");

        design.Name = request.Name.Trim();
        design.Description = request.Description.Trim();
        design.Published = request.Published;
        design.Version = Guid.NewGuid();

        var selected = row.Selected;
        var keepSelected = request.Selected ?? selected is not null;
        if (!keepSelected && selected is not null)
        {
            await selectedDesigns.DeleteAsync(selected.Id, ct);
        }
        else if (keepSelected && selected is null)
        {
            selectedDesigns.Add(new SelectedDesign { DesignId = request.Id, Name = design.Name });
        }
        else if (selected is not null)
        {
            selected.Name = design.Name;
        }

        return design.Version;
    }
}
