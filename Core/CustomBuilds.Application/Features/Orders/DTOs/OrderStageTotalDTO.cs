using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Orders.DTOs;

public sealed record OrderStageTotalDTO(
    OrderStatus Stage,
    int Count,
    decimal Total);
