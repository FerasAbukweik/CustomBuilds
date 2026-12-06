using System.ComponentModel.DataAnnotations;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Api.DTOs.Pagination;

namespace CustomBuilds.Api.DTOs.Designs;

public sealed record DesignListRequest : LazyRequestDTO
{
    public ControllerType? Platform { get; init; }

    [StringLength(100)]
    public string? Search { get; init; }
}
