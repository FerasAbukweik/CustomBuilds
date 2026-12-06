using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Utilities.Transactions;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Services;

internal sealed class ImageService(
    ICloudinaryService cloudinary,
    IImageRepository repository,
    StoreCommitCallbacks callbacks) : IImageService
{
    public async Task<Image> UploadAsync(Stream file, CancellationToken ct = default)
    {
        var (publicId, url) = await cloudinary.UploadAsync(file, $"custombuilds/catalog/{Guid.NewGuid():N}", ct);
        callbacks.OnRollback(() => DeleteAsync(publicId));

        return AddExisting(publicId, url);
    }

    public Image AddExisting(string publicId, string url)
    {
        var image = new Image(publicId, url);
        repository.Add(image);
        return image;
    }

    public Task DeleteAsync(string publicId, CancellationToken ct = default)
    {
        return cloudinary.DeleteAsync(publicId, ct);
    }

    public Task DeleteUnusedAsync(CancellationToken ct = default)
    {
        return repository.DeleteUnusedAsync(DeleteAsync, ct);
    }
}
