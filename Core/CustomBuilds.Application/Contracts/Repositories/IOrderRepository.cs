using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Customers.DTOs;
using CustomBuilds.Application.Features.Orders.Queries;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Orders.DTOs;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface IOrderRepository : IRepository<Order>
{
    Task<LazyResponseDTO<OrderDto>> List(
        ILazyRequest page,
        OrderStatus? status = null,
        OrderSearch? search = null,
        CancellationToken ct = default);
    Task<LazyResponseDTO<ShippingAddressDto>> ListShippingAddresses(
        Guid accountId,
        ILazyRequest page,
        CancellationToken ct = default);

    Task<Address[]> FindEnabledAddresses(
        Guid accountId,
        CancellationToken ct = default);

    Task<bool> DisableAddress(
        Guid accountId,
        Guid addressId,
        CancellationToken ct = default);

    Task<OrderDto?> FindForAccount(
        Guid orderId,
        Guid accountId,
        CancellationToken ct = default);
    Task<CustomerOrderSummary[]> ListCustomerOrders(
        Guid[] accountIds,
        CancellationToken ct = default);
    Task<OrderOverviewDTO> GetOverview(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default);
    Task<OrderStageTotalDTO[]> ListStageTotals(CancellationToken ct = default);
}
