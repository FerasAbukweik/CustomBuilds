using CustomBuilds.Application.Contracts.Caching;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Caching;

internal sealed class CacheGroupVersions(ApplicationDbContext db) : ICacheGroupVersions
{
    public async Task<Guid?> GetCommittedVersion(string group, CancellationToken ct = default)
    {
        // A handler inside a transaction may see changes that have not committed yet.
        if (db.Database.CurrentTransaction is not null)
            return null;

        return await db.CacheGroupVersions.Where(row => row.Name == group)
            .Select(row => row.Version).SingleAsync(ct);
    }

    public void MarkChanged(string group)
    {
        var row = db.CacheGroupVersions.Local.FindEntry(group)?.Entity
            ?? db.CacheGroupVersions.Attach(new CacheGroupVersion { Name = group }).Entity;

        row.Version = Guid.NewGuid();
    }
}
