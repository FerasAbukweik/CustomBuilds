namespace CustomBuilds.Application.Features.Designs.DTOs;

public sealed record DesignLayerDto(
    string Part,
    int Position,
    string? FrontImage,
    string? RearImage);
