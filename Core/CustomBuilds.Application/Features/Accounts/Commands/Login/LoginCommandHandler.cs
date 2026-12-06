using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.Login;

public sealed class LoginCommandHandler(IAuthService sessions)
    : IRequestHandler<LoginCommand, AccountDto?>
{
    public Task<AccountDto?> Handle(
        LoginCommand request,
        CancellationToken ct = default)
    {
        return sessions.Login(request.Identifier, request.Password, ct);
    }
}
