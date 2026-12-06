using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Customers.DTOs;
using CustomBuilds.Application.Features.Orders.Queries;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public sealed class OrderRepository(ApplicationDbContext db) : Repository<Order>(db), IOrderRepository
{
    public override Task<Order?> Find(Guid key, CancellationToken ct = default)
    {
        return Context.Orders.IgnoreAutoIncludes().SingleOrDefaultAsync(order => order.Id == key, ct);
    }

    public Task<LazyResponseDTO<OrderDto>> List(
        ILazyRequest page,
        OrderStatus? status = null,
        OrderSearch? search = null,
        CancellationToken ct = default)
    {
        var query = ApplySearch(Filter(order => status == null || order.Status == status), search);
        return query.OrderByDescending(order => order.PlacedAt).ThenBy(order => order.Id)
            .Select(OrderDtoMappingExtensions.Projection).ReadPageAsync(page, ct);
    }

    public Task<LazyResponseDTO<ShippingAddressDto>> ListShippingAddresses(
        Guid accountId,
        ILazyRequest page,
        CancellationToken ct = default)
    {
        var addresses = OwnedAddresses(accountId).Where(address => !address.Disabled);
        var orders = Context.Orders.Where(order => order.AccountId == accountId);

        return addresses.OrderByDescending(address => orders.Where(order => order.AddressId == address.Id)
                .Max(order => order.PlacedAt))
            .ThenBy(address => address.Id)
            .Select(address => new ShippingAddressDto(address.Id, address.Text)).ReadPageAsync(page, ct);
    }

    public Task<Address[]> FindEnabledAddresses(Guid accountId, CancellationToken ct = default)
    {
        return OwnedAddresses(accountId).Where(address => !address.Disabled).ToArrayAsync(ct);
    }

    public async Task<bool> DisableAddress(Guid accountId, Guid addressId, CancellationToken ct = default)
    {
        var updated = await OwnedAddresses(accountId).Where(address => address.Id == addressId)
            .ExecuteUpdateAsync(update => update.SetProperty(address => address.Disabled, true), ct);
        return updated > 0;
    }

    private IQueryable<Address> OwnedAddresses(Guid accountId)
    {
        return Context.Addresses.Where(address => Context.Orders.Any(order =>
            order.AddressId == address.Id && order.AccountId == accountId));
    }

    public Task<OrderDto?> FindForAccount(
        Guid orderId,
        Guid accountId,
        CancellationToken ct = default)
    {
        return Filter(order => order.Id == orderId && order.AccountId == accountId)
            .Select(OrderDtoMappingExtensions.Projection).SingleOrDefaultAsync(ct);
    }

    public Task<CustomerOrderSummary[]> ListCustomerOrders(
        Guid[] accountIds,
        CancellationToken ct = default)
    {
        return Filter(order => accountIds.Contains(order.AccountId))
            .Select(order => new CustomerOrderSummary(order.Id, order.AccountId, order.ShippingAddress.Text, order.PlacedAt,
                order.Total, order.Status))
            .ToArrayAsync(ct);
    }

    public async Task<OrderOverviewDTO> GetOverview(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default)
    {
        var overview = await Context.Orders
            .Where(order => order.Status == OrderStatus.Placed || (order.PlacedAt >= from && order.PlacedAt < to))
            .GroupBy(order => 1)
            .Select(group => new OrderOverviewDTO(
                group.Count(order => order.Status == OrderStatus.Placed),
                group.Where(order => order.PlacedAt >= from && order.PlacedAt < to)
                    .Select(order => new OrderMetricDTO(order.PlacedAt, order.Total, order.Items.Sum(item => item.Qty)))
                    .ToArray()))
            .SingleOrDefaultAsync(ct);

        return overview ?? new OrderOverviewDTO(0, []);
    }

    public Task<OrderStageTotalDTO[]> ListStageTotals(CancellationToken ct = default)
    {
        return Filter(order => true).GroupBy(order => order.Status)
            .Select(group => new OrderStageTotalDTO(group.Key, group.Count(), group.Sum(order => order.Total)))
            .ToArrayAsync(ct);
    }

    private IQueryable<Order> ApplySearch(
        IQueryable<Order> query,
        OrderSearch? search)
    {
        if (search is null)
        {
            return query;
        }

        if (search.Id is { } id)
        {
            query = query.Where(order => order.Id == id);
        }

        if (search.AccountIds.Length > 0)
        {
            query = query.Where(order => search.AccountIds.Contains(order.AccountId));
        }

        if (search.FromDate is { } fromDate)
        {
            var start = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(order => order.PlacedAt >= start);
        }

        if (search.Term is { } term)
        {
            var contactMatches = search.ContactMatches ?? [];
            Guid? exactId = Guid.TryParse(term, out var parsedId) ? parsedId : null;
            query = query.Where(order =>
                (exactId.HasValue ? order.Id == exactId : order.Id.ToString().ToLower().Contains(term))
                || contactMatches.Contains(order.AccountId)
                || order.Items.Any(item =>
                    (item.Accessory != null && item.Accessory.Name.ToLower().Contains(term))
                    || (item.Design != null && item.Design.Name.ToLower().Contains(term))));
        }

        return query;
    }
}
