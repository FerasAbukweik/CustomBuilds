using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.DTOs;

public sealed record ControllerPreviewDto(
    ControllerType Platform,
    ControllerPreviewOptionDto[] Options);
