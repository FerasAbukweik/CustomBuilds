using CustomBuilds.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Designs;

public sealed record PublishDesignRequest(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(600)] string Description,
    [EnumDataType(typeof(ControllerType))] ControllerType Platform,
    [Required] Guid[] OptionIds);
