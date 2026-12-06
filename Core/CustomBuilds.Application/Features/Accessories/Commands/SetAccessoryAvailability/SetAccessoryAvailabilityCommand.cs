using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Accessories.Commands.SetAccessoryAvailability;

public sealed record SetAccessoryAvailabilityCommand(
    Guid Id,
    Guid Version,
    bool Enabled) : CacheInvalidatingRequest<Guid>(CacheGroups.Accessories);
