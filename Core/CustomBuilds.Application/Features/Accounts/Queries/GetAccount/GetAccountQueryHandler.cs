using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Queries.GetAccount;

public sealed class GetAccountQueryHandler(IUsersService users)
    : IRequestHandler<GetAccountQuery, AccountDto?>
{
    public Task<AccountDto?> Handle(
        GetAccountQuery request,
        CancellationToken ct = default)
    {
        return users.FindAccount(request.AccountId, ct);
    }
}
