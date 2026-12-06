namespace CustomBuilds.Domain.Entities;

public sealed class Controller
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required ControllerType Type { get; init; }
    public required string Name { get; init; }
    public decimal BasePrice { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}
