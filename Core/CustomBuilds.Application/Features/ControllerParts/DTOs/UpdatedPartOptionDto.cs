namespace CustomBuilds.Application.Features.ControllerParts.DTOs;

public sealed record UpdatedPartOptionDto(Guid Version, Guid Id, int Position, string Thumbnail);
