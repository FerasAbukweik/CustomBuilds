using CustomBuilds.Application.Features.Accounts.DTOs;

namespace CustomBuilds.Application.Contracts.Identity;

public interface ITokensService
{
    AccountDto Issue(SessionAccountDto account);
    Task<AccountDto?> Refresh(CancellationToken ct = default);
    Task Clear(CancellationToken ct = default);
}
