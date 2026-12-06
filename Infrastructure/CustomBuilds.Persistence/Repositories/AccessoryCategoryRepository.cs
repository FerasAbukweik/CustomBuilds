using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

internal sealed class AccessoryCategoryRepository(ApplicationDbContext db) : IAccessoryCategoryRepository
{
    public async Task<AccessoryCategory> GetOrAdd(string name, CancellationToken ct = default)
    {
        var category = new AccessoryCategory(name);
        var existing = await db.Categories.SingleOrDefaultAsync(
            row => row.NormalizedName == category.NormalizedName, ct);
        if (existing is not null)
            return existing;

        db.Categories.Add(category);
        return category;
    }
}
