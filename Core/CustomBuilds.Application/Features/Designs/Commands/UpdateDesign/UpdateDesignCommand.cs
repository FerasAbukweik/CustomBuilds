using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Designs.Commands.UpdateDesign;

public sealed record UpdateDesignCommand(
    Guid Id,
    string Name,
    string Description,
    bool Published,
    Guid Version,
    bool? Selected) : CacheInvalidatingRequest<Guid>(CacheGroups.Designs);
