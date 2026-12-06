using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.DTOs;

public sealed record PartOptionDto(
    Guid Id,
    string Name,
    decimal Price,
    int Stock,
    bool Visible,
    string Color,
    string Thumbnail,
    int Position,
    string? FrontImage,
    string? RearImage);

internal static class PartOptionDtoMappingExtensions
{
    internal static PartOptionDto ToDto(this PartOption option)
    {
        return new(option.Id, option.Name, option.Price, option.Stock,
            option.Visible, option.Color, option.ThumbnailImage?.Url ?? "", option.Position,
            option.FrontImage?.Url, option.RearImage?.Url);
    }
}
