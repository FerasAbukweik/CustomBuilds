using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace CustomBuilds.Infrastructure.Services;

internal sealed class CloudinaryService(IOptions<CloudinaryOptions> options) : ICloudinaryService
{
    private Cloudinary Client()
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.CloudName) || string.IsNullOrWhiteSpace(settings.ApiKey)
            || string.IsNullOrWhiteSpace(settings.ApiSecret))
        {
            throw new InvalidOperationException("Configure the Cloudinary account in .env to manage images.");
        }

        return new Cloudinary(new Account(settings.CloudName, settings.ApiKey, settings.ApiSecret));
    }

    public async Task<(string PublicId, string Url)> UploadAsync(
        Stream image,
        string publicId,
        CancellationToken ct = default)
    {
        var folderSeparator = publicId.LastIndexOf('/');
        var assetFolder = folderSeparator >= 0 ? publicId[..folderSeparator] : null;

        var result = await Client().UploadAsync(new ImageUploadParams
        {
            File = new FileDescription("preview.webp", image),
            PublicId = publicId,
            AssetFolder = assetFolder,
            Overwrite = true
        }, ct);

        if (result.Error is not null || result.SecureUrl is null || string.IsNullOrWhiteSpace(result.PublicId))
        {
            throw new InvalidOperationException("Cloudinary could not store the image.");
        }

        return (result.PublicId, result.SecureUrl.AbsoluteUri);
    }

    public async Task DeleteAsync(string publicId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var result = await Client().DestroyAsync(new DeletionParams(publicId) { Invalidate = true });
        if (result.Result is not ("ok" or "not found"))
        {
            throw new InvalidOperationException("Cloudinary could not remove the image.");
        }
    }
}
