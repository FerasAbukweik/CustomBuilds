using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Customers.DTOs;

public sealed record CustomerOrderSummary(
    Guid Id,
    Guid AccountId,
    string Address,
    DateTimeOffset PlacedAt,
    decimal Total,
    OrderStatus Status);
