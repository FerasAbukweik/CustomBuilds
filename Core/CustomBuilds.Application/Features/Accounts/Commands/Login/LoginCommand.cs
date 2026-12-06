using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.Login;

public sealed record LoginCommand(
    string Identifier,
    string Password) : IRequest<AccountDto?>;
