namespace CustomBuilds.Application.Features.Orders.Queries;

public sealed record OrderSearch(
    Guid? Id,
    DateOnly? FromDate,
    string? Term,
    Guid[] AccountIds,
    Guid[]? ContactMatches = null);
