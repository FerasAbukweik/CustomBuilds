namespace CustomBuilds.Persistence.Caching;

internal sealed class CacheGroupVersion
{
    public required string Name { get; init; }
    public Guid Version { get; set; }
}
