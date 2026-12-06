using CustomBuilds.Application.Features.Accounts.DTOs;

namespace CustomBuilds.Security.ExtensionMethods;

internal static class AccountMapperExtensions
{
    public static IQueryable<AccountProfile> SelectProfiles(this IQueryable<StoreUser> users)
    {
        return users.Select(user => new AccountProfile(user.Id, user.UserName!, user.Email!,
            user.PhoneNumber ?? "", user.CreatedAt));
    }
}
