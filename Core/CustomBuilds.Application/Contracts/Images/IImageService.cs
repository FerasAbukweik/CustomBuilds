using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Images;

public interface IImageService
{
    Task<Image> UploadAsync(
        Stream image,
        CancellationToken ct = default);

    Image AddExisting(string publicId, string url);

    Task DeleteAsync(string publicId, CancellationToken ct = default);

    Task DeleteUnusedAsync(CancellationToken ct = default);
}
