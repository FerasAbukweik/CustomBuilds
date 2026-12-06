using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Accessories.Commands.CreateAccessory;

public sealed class CreateAccessoryCommandHandler(
    IAccessoryRepository repository,
    IAccessoryCategoryRepository categories,
    IImageService images)
    : IRequestHandler<CreateAccessoryCommand, AccessoryDto>
{
    public async Task<AccessoryDto> Handle(
        CreateAccessoryCommand request,
        CancellationToken ct = default)
    {
        var input = request.Product;
        var category = await categories.GetOrAdd(input.Category, ct);
        var image = request.Image is null ? null : await images.UploadAsync(request.Image, ct);
        var item = new Accessory(Guid.NewGuid(), input.ControllerType, input.Name, category,
            input.Price, image, input.Description);
        repository.Add(item);
        return item.ToDto();
    }
}
