using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Accessories.DTOs;

public sealed record AccessoryDto(
    Guid Id,
    string Name,
    string Category,
    decimal Price,
    string Image,
    ControllerType Platform,
    string? Description,
    string? Contents,
    bool Enabled,
    Guid Version,
    int InCartQty = 0);

internal static class AccessoryDtoMappingExtensions
{
    public static AccessoryDto ToDto(this Accessory item, int inCartQty = 0)
    {
        return new(item.Id, item.Name, item.Category.Name, item.Price,
            item.ProductImage?.Url ?? "", item.ControllerType, item.Description, item.Contents, item.Enabled, item.Version, inCartQty);
    }
}
