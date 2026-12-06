namespace CustomBuilds.Application.Features.ControllerParts.Commands.UpdatePart;

public sealed record PartOptionValues(
    string Name,
    decimal Price,
    int Stock,
    bool Visible);
