using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.ControllerParts;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Carts.DTOs;

public sealed record CartItemDto(
    Guid Key,
    Guid? Id,
    ControllerType? Platform,
    string Name,
    string Details,
    decimal Price,
    int Qty,
    string Image,
    bool Enabled,
    ControllerPreviewDto? Preview = null);

public static class CartItemDtoMappingExtensions
{
    public static CartItemDto ToDto(this CartItem item)
    {
        if (item.Accessory is { } accessory)
        {
            return new(item.Id, accessory.Id, accessory.ControllerType, accessory.Name, accessory.Category.Name,
                accessory.Price, item.Quantity, accessory.ProductImage?.Url ?? "", accessory.Enabled);
        }

        var design = item.Design!;
        var platform = design.Controller.Type;
        var basePrice = design.Controller.BasePrice;
        var parts = design.PartOptions.ToDictionary(option => option.Part.Name);
        var configuration = ControllerBuildOptions.ToConfiguration(platform, basePrice, parts);
        var price = basePrice + design.PartOptions.Sum(option => option.Price);
        var details = string.Join(" · ", configuration.Options.Where(option => parts[option.Part].Position != 0)
            .Select(option => option.Name));

        return new(item.Id, null, null, design.Name, details, price, item.Quantity, "", true,
            new ControllerPreviewDto(platform, design.PartOptions.Select(option => option.ToPreviewDto()).ToArray()));
    }
}
