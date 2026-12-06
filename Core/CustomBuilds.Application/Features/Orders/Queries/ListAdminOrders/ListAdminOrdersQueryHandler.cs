using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.Queries;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListAdminOrders;

public sealed class ListAdminOrdersQueryHandler(
    IOrderRepository orders,
    IUsersService directory)
    : IRequestHandler<ListAdminOrdersQuery, LazyResponseDTO<OrderDto>>
{
    public async Task<LazyResponseDTO<OrderDto>> Handle(
        ListAdminOrdersQuery request,
        CancellationToken ct = default)
    {
        var term = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim().ToLowerInvariant();
        var matchingAccounts = term is not null ? await directory.FindIdsByContact(term, ct) : [];
        Guid[] accountIds = request.AccountId is { } accountId ? [accountId] : [];
        var search = new OrderSearch(request.OrderId, request.FromDate, term, accountIds, matchingAccounts);
        var records = await orders.List(request.Page, request.Status, search, ct);
        var accounts = await directory.FindMany(records.Data.Select(order => order.AccountId).Distinct().ToArray(), ct);

        return new(records.TotalCount, records.Data.Select(order => order.WithCustomer(accounts.GetValueOrDefault(order.AccountId))).ToArray());
    }
}
