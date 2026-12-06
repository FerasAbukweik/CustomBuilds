using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Utilities.Transactions;

namespace CustomBuilds.Application.Utilities.Caching;

public sealed class RequestCacheInvalidator(
    Lazy<ICacheGroupVersions> versions,
    Lazy<IRequestCache> cache,
    StoreCommitCallbacks callbacks)
{
    public void Invalidate(ICacheInvalidationRequest request)
    {
        foreach (var group in request.Groups)
        {
            // Persist the revision with the business change. Redis cleanup can then be retried or missed safely.
            versions.Value.MarkChanged(group);
            callbacks.Add(() => cache.Value.RemoveByPrefix(group + ":"));
        }
    }
}
