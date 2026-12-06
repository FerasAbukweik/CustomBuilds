namespace CustomBuilds.Application.Utilities.Caching;

public interface ICacheInvalidationRequest
{
    string[] Groups { get; }
}
