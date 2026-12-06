using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Designs;

public sealed record EditDesignRequest(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(600)] string Description,
    bool Published,
    Guid Version,
    bool? Selected);
