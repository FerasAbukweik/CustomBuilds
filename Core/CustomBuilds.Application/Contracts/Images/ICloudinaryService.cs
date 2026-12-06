namespace CustomBuilds.Application.Contracts.Images;

public interface ICloudinaryService
{
    Task<(string PublicId, string Url)> UploadAsync(
        Stream image,
        string publicId,
        CancellationToken ct = default);

    Task DeleteAsync(string publicId, CancellationToken ct = default);
}
