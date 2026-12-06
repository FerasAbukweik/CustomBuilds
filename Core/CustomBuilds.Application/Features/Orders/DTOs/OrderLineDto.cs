using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Domain.Entities;
using System.Text.Json.Serialization;

namespace CustomBuilds.Application.Features.Orders.DTOs;

public sealed record OrderLineDto(
    string Name,
    decimal ItemPrice,
    int Qty,
    decimal Total,
    string Image,
    ControllerType? ControllerType,
    [property: JsonIgnore] string Description,
    [property: JsonIgnore] string[] OptionNames,
    DesignLayerDto[]? Layers)
{
    public string Details => OptionNames.Length == 0 ? Description : string.Join(" · ", OptionNames);
}
