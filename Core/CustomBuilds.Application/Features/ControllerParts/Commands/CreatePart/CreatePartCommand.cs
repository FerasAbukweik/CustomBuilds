using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.CreatePart;

public sealed record CreatePartCommand(Guid ControllerId, string Name, string Side, int DisplayOrder)
    : CacheInvalidatingRequest<PartInventoryDto>(CacheGroups.ControllerParts);
