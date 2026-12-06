using CustomBuilds.Application.Features.Accounts.DTOs;

namespace CustomBuilds.Application.Contracts.Identity;

public interface IRefreshTokenService
{
    string Issue(Guid userId);
    Task<SessionAccountDto?> Consume(
        string? token,
        CancellationToken ct = default);
    Task Revoke(
        string? token,
        CancellationToken ct = default);
}
