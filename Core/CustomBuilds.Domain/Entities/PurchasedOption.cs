namespace CustomBuilds.Domain.Entities;

public sealed record PurchasedOption(
    string Part,
    Guid OptionId,
    string Name,
    decimal Price);
