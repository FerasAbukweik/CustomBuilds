using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.ControllerParts.DTOs;

public sealed record ControllerBuildPriceDto(
    string Name,
    decimal Price,
    ControllerConfiguration Configuration)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public Controller Controller { get; init; } = null!;

    public PartOption[] SelectedOptions { get; init; } = [];
}
