using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Orders.Queries.ListOrderStageTotals;

public sealed record ListOrderStageTotalsQuery : IRequest<OrderStageTotalDTO[]>, ICachedRequest
{
    public string Prefix => CacheGroups.OrderReports;

    public string Key()
    {
        return "stage-totals";
    }
}
