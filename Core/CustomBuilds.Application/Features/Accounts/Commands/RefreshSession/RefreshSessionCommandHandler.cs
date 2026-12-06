using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.RefreshSession;

public sealed class RefreshSessionCommandHandler(IAuthService sessions)
    : IRequestHandler<RefreshSessionCommand, AccountDto?>
{
    public Task<AccountDto?> Handle(
        RefreshSessionCommand request,
        CancellationToken ct = default)
    {
        return sessions.Refresh(ct);
    }
}
