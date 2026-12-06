using CustomBuilds.Domain.Entities;
namespace CustomBuilds.Application.Features.ControllerParts.DTOs;

public sealed record ControllerPriceDto(
    Guid Id,
    ControllerType Platform,
    decimal BasePrice,
    Guid Version);
