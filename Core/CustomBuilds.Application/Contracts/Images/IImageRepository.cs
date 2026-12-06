using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Images;

public interface IImageRepository
{
    void Add(Image image);

    Task DeleteUnusedAsync(
        Func<string, CancellationToken, Task> delete,
        CancellationToken ct = default);
}
