using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IAccessoryCategoryRepository
{
    Task<AccessoryCategory> GetOrAdd(string name, CancellationToken ct = default);
}
