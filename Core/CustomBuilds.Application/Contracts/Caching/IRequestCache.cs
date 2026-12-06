namespace CustomBuilds.Application.Contracts.Caching;

public interface IRequestCache
{
    Task<(bool Found, T? Value)> Get<T>(string key);

    Task Set<T>(
        string key,
        T value,
        int? absoluteExpirationMinutes = null,
        int? slidingExpirationMinutes = null);

    Task Set<T>(
        string prefix,
        string key,
        T value,
        int? absoluteExpirationMinutes = null,
        int? slidingExpirationMinutes = null);

    Task Remove(string key);
    Task RemoveByPrefix(string prefix);
}
