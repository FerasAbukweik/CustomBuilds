using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListOrderStageTotals;

public sealed class ListOrderStageTotalsQueryHandler(IOrderRepository orders)
    : IRequestHandler<ListOrderStageTotalsQuery, OrderStageTotalDTO[]>
{
    public Task<OrderStageTotalDTO[]> Handle(
        ListOrderStageTotalsQuery request,
        CancellationToken ct = default)
    {
        return orders.ListStageTotals(ct);
    }
}
