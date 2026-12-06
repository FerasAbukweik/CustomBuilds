using CustomBuilds.Application.Features.Accounts.DTOs;

namespace CustomBuilds.Application.Contracts.Identity;

public interface IAuthService
{
    Task<AccountDto> Register(
        string email,
        string phone,
        string username,
        string password,
        CancellationToken ct = default);
    Task<AccountDto?> Login(
        string identifier,
        string password,
        CancellationToken ct = default);
    Task<AccountDto?> Refresh(CancellationToken ct = default);
    Task Logout(CancellationToken ct = default);
}
