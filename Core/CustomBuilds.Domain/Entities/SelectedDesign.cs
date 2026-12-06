namespace CustomBuilds.Domain.Entities;

public sealed class SelectedDesign
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid DesignId { get; init; }
    public required string Name { get; set; }
}
