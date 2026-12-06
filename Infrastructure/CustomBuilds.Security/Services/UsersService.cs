using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Security.ExtensionMethods;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Security.Services;

internal sealed class UsersService(ApplicationSecurityDbContext db) : IUsersService
{
    public Task<AccountDto?> FindAccount(Guid accountId, CancellationToken ct = default)
    {
        return db.Users.Where(user => user.Id == accountId)
            .Select(user => new AccountDto(user.Id, user.Email!))
            .SingleOrDefaultAsync(ct);
    }

    public Task<LazyResponseDTO<AccountProfile>> List(
        ILazyRequest page,
        CancellationToken ct = default)
    {
        return db.Users.OrderBy(user => user.UserName).ThenBy(user => user.Id)
            .SelectProfiles().ReadPageAsync(page, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, AccountProfile>> FindMany(
        Guid[] accountIds,
        CancellationToken ct = default)
    {
        if (accountIds.Length == 0)
        {
            return new Dictionary<Guid, AccountProfile>();
        }

        return await db.Users.Where(user => accountIds.Contains(user.Id)).SelectProfiles()
            .ToDictionaryAsync(user => user.Id, ct);
    }

    public Task<AccountProfile?> Find(Guid id)
    {
        return db.Users.Where(user => user.Id == id).SelectProfiles().SingleOrDefaultAsync();
    }

    public Task<Guid[]> FindIdsByContact(
        string term,
        CancellationToken ct = default)
    {
        return db.Users.Where(user => (user.UserName != null && user.UserName.ToLower().Contains(term))
            || (user.Email != null && user.Email.ToLower().Contains(term)))
            .Select(user => user.Id).ToArrayAsync(ct);
    }
}
