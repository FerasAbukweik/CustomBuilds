using CustomBuilds.Application.Contracts.Images;
using System.Text.Json;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Utilities.Caching;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Import;

public sealed class CatalogImageImport(ApplicationDbContext db, IImageService images, IRequestCache cache)
{
    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var entries = ReadManifest<CatalogImageEntry[]>("catalog-images.json");
        var existingIds = await db.Images.Select(image => image.PublicId).ToArrayAsync(ct);
        var registered = existingIds.ToHashSet(StringComparer.Ordinal);
        var added = 0;

        foreach (var entry in entries.Where(IsStorefrontImage))
        {
            if (registered.Add(entry.PublicId))
            {
                images.AddExisting(entry.PublicId, entry.Url);
                added++;
            }
        }

        await db.SaveChangesAsync(ct);
        await cache.RemoveByPrefix(CacheGroups.Accessories);
        return added;
    }

    internal static bool IsStorefrontImage(CatalogImageEntry entry)
    {
        return entry.PublicId.StartsWith("custombuilds/site/", StringComparison.Ordinal)
            || entry.PublicId.StartsWith("custombuilds/accessories/", StringComparison.Ordinal);
    }

    internal static T ReadManifest<T>(string name)
    {
        using var manifest = typeof(CatalogImageImport).Assembly
            .GetManifestResourceStream($"CustomBuilds.Persistence.Import.{name}")
            ?? throw new InvalidOperationException($"The image manifest {name} is missing.");

        return JsonSerializer.Deserialize<T>(manifest, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException($"The image manifest {name} is empty.");
    }
}
