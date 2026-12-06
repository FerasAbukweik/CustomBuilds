using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Designs.Commands.PublishDesign;

public sealed record PublishDesignCommand(
    string Name,
    string Description,
    ControllerType Platform,
    Guid[] OptionIds) : CacheInvalidatingRequest<DesignDto>(CacheGroups.Designs);
