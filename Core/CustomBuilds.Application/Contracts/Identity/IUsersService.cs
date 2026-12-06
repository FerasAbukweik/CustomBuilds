using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Accounts.DTOs;

namespace CustomBuilds.Application.Contracts.Identity;

public interface IUsersService
{
    Task<AccountDto?> FindAccount(Guid accountId, CancellationToken ct = default);
    Task<LazyResponseDTO<AccountProfile>> List(
        ILazyRequest page,
        CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, AccountProfile>> FindMany(
        Guid[] accountIds,
        CancellationToken ct = default);
    Task<Guid[]> FindIdsByContact(
        string term,
        CancellationToken ct = default);
    Task<AccountProfile?> Find(Guid id);
}
