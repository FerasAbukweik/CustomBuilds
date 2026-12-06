namespace CustomBuilds.Application.Utilities.Caching;

public interface ICachedRequest
{
    string Prefix { get; }
    bool ShouldCache => true;
    string Key();
}
