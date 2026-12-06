using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.UpdatePart;

public sealed record UpdatePartCommand(
    Guid PartId,
    Guid Version,
    Guid? Id,
    PartOptionValues Option,
    Stream? Thumbnail,
    bool RemoveThumbnail) : CacheInvalidatingRequest<UpdatedPartOptionDto>(CacheGroups.ControllerParts, CacheGroups.Designs);
