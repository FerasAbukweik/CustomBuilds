using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.DTOs;

public sealed record ControllerPreviewOptionDto(
    Guid Id,
    string Part,
    int Position,
    string? FrontImage,
    string? RearImage);

internal static class ControllerPreviewOptionMappingExtensions
{
    internal static ControllerPreviewOptionDto ToPreviewDto(this PartOption option)
    {
        return new(option.Id, option.Part.Name, option.Position, option.FrontImage?.Url, option.RearImage?.Url);
    }
}
