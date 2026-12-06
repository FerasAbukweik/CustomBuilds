using CustomBuilds.Application.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Customers.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Customers.Queries.ListCustomers;

public sealed class ListCustomersQueryHandler(
    IOrderRepository orders,
    IUsersService directory)
    : IRequestHandler<ListCustomersQuery, LazyResponseDTO<CustomerDto>>
{
    public async Task<LazyResponseDTO<CustomerDto>> Handle(
        ListCustomersQuery request,
        CancellationToken ct = default)
    {
        var accounts = await directory.List(request.Page, ct);
        if (accounts.Data.Length == 0)
        {
            return new(accounts.TotalCount, []);
        }

        var records = await orders.ListCustomerOrders(accounts.Data.Select(user => user.Id).ToArray(), ct);
        var history = records.OrderByDescending(order => order.PlacedAt).ToLookup(order => order.AccountId);

        var customers = accounts.Data.Select(user =>
        {
            var customerOrders = history[user.Id];
            return user.ToDto(
                customerOrders.FirstOrDefault()?.Address ?? "",
                customerOrders.Select(order => order.Id).ToArray(),
                customerOrders.Sum(order => order.Total),
                customerOrders.Count(order => order.Status != OrderStatus.Delivered));
        }).ToArray();

        return new(accounts.TotalCount, customers);
    }
}
