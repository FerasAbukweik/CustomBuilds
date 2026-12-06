using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Decorators;

public sealed class CachingDecorator<TRequest, TResponse>(
    IRequestHandler<TRequest, TResponse> inner,
    Lazy<IRequestCache> cache,
    Lazy<ICacheGroupVersions> versions,
    RequestCacheInvalidator invalidator)
    : IRequestHandler<TRequest, TResponse> where TRequest : class
{
    public async Task<TResponse> Handle(
        TRequest request,
        CancellationToken ct = default)
    {
        if (request is ICacheInvalidationRequest write)
        {
            var result = await inner.Handle(request, ct);
            invalidator.Invalidate(write);
            return result;
        }

        if (request is not ICachedRequest { ShouldCache: true } read)
            return await inner.Handle(request, ct);

        var version = await versions.Value.GetCommittedVersion(read.Prefix, ct);
        if (version is null)
            return await inner.Handle(request, ct);

        // Keep the version captured before the read, even if a concurrent write commits during a cache miss.
        var key = $"{version:N}:{read.Key()}";
        var (found, value) = await cache.Value.Get<TResponse>($"{read.Prefix}:{key}");
        if (found)
            return value!;

        var response = await inner.Handle(request, ct);
        if (response is not null)
            await cache.Value.Set(read.Prefix, key, response);

        return response;
    }
}

public sealed class CachingDecorator<TRequest>(
    IRequestHandler<TRequest> inner,
    RequestCacheInvalidator invalidator)
    : IRequestHandler<TRequest> where TRequest : class
{
    public async Task Handle(
        TRequest request,
        CancellationToken ct = default)
    {
        await inner.Handle(request, ct);

        if (request is ICacheInvalidationRequest write)
            invalidator.Invalidate(write);
    }
}
