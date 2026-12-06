namespace CustomBuilds.Application.Contracts.Caching;

public interface ICacheGroupVersions
{
    Task<Guid?> GetCommittedVersion(string group, CancellationToken ct = default);
    void MarkChanged(string group);
}
