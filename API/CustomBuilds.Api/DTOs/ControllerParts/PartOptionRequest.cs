using CustomBuilds.Api.Validation;

namespace CustomBuilds.Api.DTOs.ControllerParts;

public sealed record PartOptionRequest(
    string Name,
    decimal Price,
    int Stock,
    bool Visible,
    [ImageSize] IFormFile? Thumbnail,
    bool RemoveThumbnail);
