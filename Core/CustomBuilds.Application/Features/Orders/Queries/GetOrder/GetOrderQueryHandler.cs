using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Orders.Queries.GetOrder;

public sealed class GetOrderQueryHandler(IOrderRepository orders) : IRequestHandler<GetOrderQuery, OrderDto?>
{
    public Task<OrderDto?> Handle(
        GetOrderQuery request,
        CancellationToken ct = default)
    {
        return orders.FindForAccount(request.Id, request.AccountId, ct);
    }
}
