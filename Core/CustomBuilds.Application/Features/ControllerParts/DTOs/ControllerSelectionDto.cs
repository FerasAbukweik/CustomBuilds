using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.DTOs;

public sealed record ControllerSelectionDto(Controller Controller, ControllerPart[] Parts);
