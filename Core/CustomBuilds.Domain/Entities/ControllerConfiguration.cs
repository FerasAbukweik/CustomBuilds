namespace CustomBuilds.Domain.Entities;

public sealed record ControllerConfiguration(
    ControllerType ControllerType,
    decimal BasePrice,
    PurchasedOption[] Options);
