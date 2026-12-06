namespace CustomBuilds.Infrastructure.Options;

internal sealed class RedisOptions
{
    public const string SectionName = "Redis";

    public string InstanceName { get; set; } = string.Empty;
    public TimeSpan AbsoluteExpiration { get; set; }
    public TimeSpan SlidingExpiration { get; set; }
}
