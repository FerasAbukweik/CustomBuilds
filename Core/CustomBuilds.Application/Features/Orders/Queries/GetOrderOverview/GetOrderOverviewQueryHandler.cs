using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Application.Features.Orders.Queries.GetOrderOverview;

public sealed class GetOrderOverviewQueryHandler(IOrderRepository orders)
    : IRequestHandler<GetOrderOverviewQuery, OrderOverviewDTO>
{
    public Task<OrderOverviewDTO> Handle(
        GetOrderOverviewQuery request,
        CancellationToken ct = default)
    {
        if (request.To <= request.From || request.To - request.From > TimeSpan.FromDays(15))
        {
            throw new BusinessRuleException("Choose a reporting period of up to 15 days.");
        }

        return orders.GetOverview(request.From, request.To, ct);
    }
}
