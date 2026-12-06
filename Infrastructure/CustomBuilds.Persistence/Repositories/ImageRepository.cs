using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CustomBuilds.Persistence.Repositories;

internal sealed class ImageRepository(
    ApplicationDbContext db,
    IUnitOfWork<ApplicationDbContext> unitOfWork,
    ILogger<ImageRepository> logger) : IImageRepository
{
    private static readonly string[] StorefrontImageIds = CatalogImageImport
        .ReadManifest<CatalogImageEntry[]>("catalog-images.json")
        .Where(CatalogImageImport.IsStorefrontImage)
        .Select(entry => entry.PublicId)
        .ToArray();

    public void Add(Image image)
    {
        db.Images.Add(image);
    }

    public async Task DeleteUnusedAsync(
        Func<string, CancellationToken, Task> delete,
        CancellationToken ct = default)
    {
        var candidates = await Unused().AsNoTracking().Select(image => new { image.Id, image.PublicId }).ToArrayAsync(ct);

        foreach (var image in candidates)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await unitOfWork.Begin(async token =>
                {
                    // The uncommitted deletion blocks new references until Cloudinary confirms removal.
                    var removed = await Unused().Where(item => item.Id == image.Id).ExecuteDeleteAsync(token);
                    if (removed == 0)
                        return;

                    await delete(image.PublicId, token);
                    await unitOfWork.Commit(CancellationToken.None);
                }, ct);
            }
            catch (Exception error) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(error, "Unable to clean up image {ImageId}.", image.Id);
            }
        }
    }

    private IQueryable<Image> Unused()
    {
        return db.Images.Where(image => !StorefrontImageIds.Contains(image.PublicId) &&
            !db.Accessories.Any(accessory => accessory.ProductImageId == image.Id) &&
            !db.PartOptions.Any(option => option.ThumbnailImageId == image.Id
                || option.FrontImageId == image.Id || option.RearImageId == image.Id));
    }
}
