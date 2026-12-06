using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Commands.RefreshSession;

public sealed record RefreshSessionCommand : IRequest<AccountDto?>;
