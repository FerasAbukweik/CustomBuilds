namespace CustomBuilds.Api.DTOs.Accessories;

public sealed record UpdateAccessoryRequest(
    Guid Version,
    AccessoryRequest Product);
