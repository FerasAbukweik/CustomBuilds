using System.Text.Json;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Infrastructure.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace CustomBuilds.Infrastructure.Caching;

internal sealed class RedisRequestCache(
    IConnectionMultiplexer redis,
    IDistributedCache distributedCache,
    IOptions<RedisOptions> redisOptions,
    ILogger<RedisRequestCache> logger) : IRequestCache
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<(bool Found, T? Value)> Get<T>(string key)
    {
        try
        {
            var data = await distributedCache.GetAsync(key);
            return data is null ? (false, default) : (true, JsonSerializer.Deserialize<T>(data, JsonOptions));
        }
        catch (Exception error) when (error is RedisException or RedisTimeoutException or JsonException)
        {
            logger.LogWarning(error, "Could not read the request cache");
            return (false, default);
        }
    }

    public async Task Set<T>(
        string key,
        T value,
        int? absoluteExpirationMinutes = null,
        int? slidingExpirationMinutes = null)
    {
        try
        {
            var settings = redisOptions.Value;
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = absoluteExpirationMinutes is { } absolute
                    ? TimeSpan.FromMinutes(absolute)
                    : settings.AbsoluteExpiration,
                SlidingExpiration = slidingExpirationMinutes is { } sliding
                    ? TimeSpan.FromMinutes(sliding)
                    : settings.SlidingExpiration
            };

            await distributedCache.SetStringAsync(key, JsonSerializer.Serialize(value), options);
        }
        catch (Exception error) when (error is RedisException or RedisTimeoutException)
        {
            logger.LogWarning(error, "Could not populate the request cache");
        }
    }

    public Task Set<T>(
        string prefix,
        string key,
        T value,
        int? absoluteExpirationMinutes = null,
        int? slidingExpirationMinutes = null)
    {
        return Set<T>(
            key: $"{prefix}:{key}",
            value: value,
            absoluteExpirationMinutes: absoluteExpirationMinutes,
            slidingExpirationMinutes: slidingExpirationMinutes);
    }

    public async Task Remove(string key)
    {
        try
        {
            await distributedCache.RemoveAsync(key);
        }
        catch (Exception error) when (error is RedisException or RedisTimeoutException)
        {
            logger.LogWarning(error, "Could not remove the request cache key");
        }
    }

    public async Task RemoveByPrefix(string prefix)
    {
        var pattern = $"{redisOptions.Value.InstanceName}{prefix}*";
        try
        {
            var database = redis.GetDatabase();
            foreach (var endpoint in redis.GetEndPoints())
            {
                var server = redis.GetServer(endpoint);
                if (server.IsReplica) continue;

                const int batchSize = 128;
                await foreach (var keys in server.KeysAsync(database.Database, pattern, pageSize: batchSize).Chunk(batchSize))
                {
                    await Task.WhenAll(keys.Select(key => database.KeyDeleteAsync(key)));
                }
            }
        }
        catch (Exception error) when (error is RedisException or RedisTimeoutException)
        {
            logger.LogWarning(error, "Could not remove request cache keys with prefix {Prefix}", prefix);
        }
    }
}
