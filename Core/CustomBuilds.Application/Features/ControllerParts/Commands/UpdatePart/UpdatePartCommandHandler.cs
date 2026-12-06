using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Contracts.Images;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.UpdatePart;

public sealed class UpdatePartCommandHandler(IControllerPartRepository repository, IImageService images)
    : IRequestHandler<UpdatePartCommand, UpdatedPartOptionDto>
{
    public async Task<UpdatedPartOptionDto> Handle(
        UpdatePartCommand request,
        CancellationToken ct = default)
    {
        var option = request.Option;
        var inventory = await repository.FindForEdit(request.PartId, request.Id, ct)
            ?? throw new NotFoundException("Part not found.");
        if (inventory.Version != request.Version)
            throw new ConflictException("Reload the part before updating it.");

        var current = inventory.Options.FirstOrDefault(item => item.Id == request.Id);
        if (request.Id is not null && current is null)
            throw new NotFoundException("Controller option not found.");

        var thumbnail = request.RemoveThumbnail ? null : current?.ThumbnailImage;
        if (request.Thumbnail is not null)
            thumbnail = await images.UploadAsync(request.Thumbnail, ct);

        var updated = inventory.Set(request.Id, option.Name, option.Price, option.Stock, option.Visible, thumbnail);
        return new(inventory.Version, updated.Id, updated.Position, updated.ThumbnailImage?.Url ?? "");
    }
}
