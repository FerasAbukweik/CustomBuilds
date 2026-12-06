namespace CustomBuilds.Domain.Entities;

public sealed class AccessoryCategory
{
    private AccessoryCategory() { }

    public AccessoryCategory(string name)
    {
        Name = name.Trim();
        NormalizedName = Name.ToUpperInvariant();
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
    public string NormalizedName { get; private set; } = null!;
}
