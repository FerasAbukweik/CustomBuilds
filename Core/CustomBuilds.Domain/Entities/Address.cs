namespace CustomBuilds.Domain.Entities;

public sealed class Address
{
    public const int MaxEnabledPerAccount = 6;

    private Address() { }

    public Address(string text)
    {
        Text = text.Trim();
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public bool Disabled { get; private set; }
    public string Text { get; private set; } = null!;
}
