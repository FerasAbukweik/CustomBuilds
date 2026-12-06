namespace CustomBuilds.Application.Features.Orders.DTOs;

public sealed record OrderOverviewDTO(
    int Queued,
    OrderMetricDTO[] Metrics);
