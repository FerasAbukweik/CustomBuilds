namespace CustomBuilds.Api.DTOs.Accessories;

public sealed record SetAccessoryAvailabilityRequest(
    Guid Version,
    bool Enabled);
