using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.RegisterAccount;

public sealed record RegisterAccountCommand(
    string Email,
    string Phone,
    string Username,
    string Password) : IRequest<AccountDto>;
