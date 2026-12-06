namespace CustomBuilds.Application.Features.ControllerParts.DTOs;

public sealed record PartInventoryDto(
    Guid Id,
    string Key,
    Guid Version,
    PartOptionDto[] Options,
    int DisplayOrder,
    Guid? DefaultOptionId,
    string Side);
