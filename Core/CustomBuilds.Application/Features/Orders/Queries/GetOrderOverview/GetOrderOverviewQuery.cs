using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;

namespace CustomBuilds.Application.Features.Orders.Queries.GetOrderOverview;

public sealed record GetOrderOverviewQuery(
    DateTimeOffset From,
    DateTimeOffset To) : IRequest<OrderOverviewDTO>, ICachedRequest
{
    public string Prefix => CacheGroups.OrderReports;

    public string Key()
    {
        return $"overview:{From.UtcTicks}:{To.UtcTicks}";
    }
}
