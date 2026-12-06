using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Accessories.Commands.CreateAccessory;

public sealed record CreateAccessoryCommand(
    AccessoryValues Product,
    Stream? Image = null) : CacheInvalidatingRequest<AccessoryDto>(CacheGroups.Accessories);
