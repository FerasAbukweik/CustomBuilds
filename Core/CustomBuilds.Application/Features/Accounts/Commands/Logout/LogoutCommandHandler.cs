using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.Logout;

public sealed class LogoutCommandHandler(IAuthService sessions)
    : IRequestHandler<LogoutCommand>
{
    public Task Handle(
        LogoutCommand request,
        CancellationToken ct = default)
    {
        return sessions.Logout(ct);
    }
}
