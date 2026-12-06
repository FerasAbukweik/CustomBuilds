using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.RegisterAccount;

public sealed class RegisterAccountCommandHandler(IAuthService sessions)
    : IRequestHandler<RegisterAccountCommand, AccountDto>
{
    public Task<AccountDto> Handle(
        RegisterAccountCommand request,
        CancellationToken ct = default)
    {
        return sessions.Register(request.Email, request.Phone, request.Username, request.Password, ct);
    }
}
