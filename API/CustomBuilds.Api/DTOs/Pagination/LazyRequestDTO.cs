using CustomBuilds.Application.Contracts.Pagination;
using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Pagination;

public record LazyRequestDTO : ILazyRequest
{
    [Required, Range(0, int.MaxValue)]
    public int Taken { get; init; }

    [Range(1, 100)]
    public int SectionSize { get; init; } = 20;
}
