namespace CustomBuilds.Application.Features.Orders.DTOs;

public sealed record OrderMetricDTO(
    DateTimeOffset PlacedAt,
    decimal Total,
    int Units);
