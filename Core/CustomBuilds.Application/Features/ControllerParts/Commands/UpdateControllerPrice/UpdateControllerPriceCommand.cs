using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.Commands.UpdateControllerPrice;

public sealed record UpdateControllerPriceCommand(
    ControllerType Platform,
    Guid Version,
    decimal? BasePrice) : CacheInvalidatingRequest<Guid>(CacheGroups.ControllerPrices, CacheGroups.Designs);
