using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Orders.Commands.AdvanceOrder;

public sealed record AdvanceOrderCommand(
    Guid Id,
    Guid Version,
    OrderStatus Stage,
    string? Carrier,
    string? TrackingNumber) : CacheInvalidatingRequest<Guid>(CacheGroups.OrderReports);
