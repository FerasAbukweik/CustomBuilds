using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Accessories.Commands.UpdateAccessory;

public sealed record UpdateAccessoryCommand(
    Guid Id,
    Guid Version,
    AccessoryValues Product,
    Stream? Image,
    bool RemoveImage) : CacheInvalidatingRequest<UpdatedAccessoryDto>(CacheGroups.Accessories);
