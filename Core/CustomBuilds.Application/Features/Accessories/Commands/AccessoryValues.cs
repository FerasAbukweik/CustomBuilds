using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Accessories.Commands;

public sealed record AccessoryValues(
    ControllerType ControllerType,
    string Name,
    string Category,
    decimal Price,
    string? Description);
