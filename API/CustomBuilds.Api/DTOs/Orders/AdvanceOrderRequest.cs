using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Api.DTOs.Orders;

public sealed record AdvanceOrderRequest(
    Guid Version,
    OrderStatus Stage,
    string? Carrier,
    string? TrackingNumber);
