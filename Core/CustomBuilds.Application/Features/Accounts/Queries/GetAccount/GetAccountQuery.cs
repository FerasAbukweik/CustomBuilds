using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Accounts.Queries.GetAccount;

public sealed record GetAccountQuery(
    Guid AccountId) : IRequest<AccountDto?>;
