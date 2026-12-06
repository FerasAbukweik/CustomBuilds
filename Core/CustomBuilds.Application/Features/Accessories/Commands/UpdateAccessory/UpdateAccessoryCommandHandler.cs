using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Exceptions;

namespace CustomBuilds.Application.Features.Accessories.Commands.UpdateAccessory;

public sealed class UpdateAccessoryCommandHandler(
    IAccessoryRepository repository,
    IAccessoryCategoryRepository categories,
    IImageService images)
    : IRequestHandler<UpdateAccessoryCommand, UpdatedAccessoryDto>
{
    public async Task<UpdatedAccessoryDto> Handle(
        UpdateAccessoryCommand request,
        CancellationToken ct = default)
    {
        var item = await repository.Find(request.Id, ct) ?? throw new NotFoundException("Accessory not found.");
        if (item.Version != request.Version)
            throw new ConflictException("Reload the accessory before editing.");

        var input = request.Product;
        var category = string.Equals(item.Category.Name, input.Category.Trim(), StringComparison.OrdinalIgnoreCase)
            ? item.Category
            : await categories.GetOrAdd(input.Category, ct);
        var image = request.RemoveImage ? null : item.ProductImage;
        if (request.Image is not null)
            image = await images.UploadAsync(request.Image, ct);

        item.Update(input.ControllerType, input.Name, category, input.Price, image, input.Description);
        return new(item.Version, item.ProductImage?.Url ?? "");
    }
}
