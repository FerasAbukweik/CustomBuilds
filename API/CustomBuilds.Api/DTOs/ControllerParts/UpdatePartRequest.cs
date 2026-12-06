namespace CustomBuilds.Api.DTOs.ControllerParts;

public sealed record UpdatePartRequest(
    Guid PartId,
    Guid Version,
    Guid? Id,
    PartOptionRequest Option);
