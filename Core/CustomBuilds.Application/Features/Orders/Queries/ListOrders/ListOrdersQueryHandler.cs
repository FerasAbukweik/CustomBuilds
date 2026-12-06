using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.ListOrders;

public sealed class ListOrdersQueryHandler(IOrderRepository orders)
    : IRequestHandler<ListOrdersQuery, LazyResponseDTO<OrderDto>>
{
    public Task<LazyResponseDTO<OrderDto>> Handle(
        ListOrdersQuery request,
        CancellationToken ct = default)
    {
        var term = request.Search?.Trim();
        var isOrderId = Guid.TryParse(term, out var id);
        var search = new OrderSearch(
            isOrderId ? id : null,
            null,
            isOrderId || string.IsNullOrEmpty(term) ? null : term.ToLowerInvariant(),
            [request.AccountId]);

        return orders.List(request.Page, search: search, ct: ct);
    }
}
