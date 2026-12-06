using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Application.Contracts.Pagination;

public interface ILazyRequest
{
    [Required, Range(0, int.MaxValue)]
    int Taken { get; }

    [Required, Range(0, int.MaxValue)]
    int SectionSize { get; }
}
