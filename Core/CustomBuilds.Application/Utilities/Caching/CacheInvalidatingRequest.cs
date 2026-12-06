using System.Text.Json.Serialization;

namespace CustomBuilds.Application.Utilities.Caching;

public abstract record CacheInvalidatingRequest<TResponse>(
    [property: JsonIgnore] params string[] Groups)
    : IRequest<TResponse>, ICacheInvalidationRequest;
