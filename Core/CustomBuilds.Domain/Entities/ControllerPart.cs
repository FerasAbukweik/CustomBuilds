using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Domain.Entities;

public sealed class ControllerPart
{
    private readonly List<PartOption> options = [];
    private ControllerPart() { }

    public ControllerPart(
        ControllerType controllerType,
        string key,
        PartOption[] initialOptions,
        string side = "Front",
        int displayOrder = 0,
        int defaultPosition = 0,
        Guid? version = null)
    {
        var separator = key.IndexOf(':');
        ControllerType = controllerType;
        Name = key[(separator + 1)..];
        ControllerSide = side;
        DisplayOrder = displayOrder;
        Version = version ?? Guid.NewGuid();

        foreach (var option in initialOptions)
            Add(option);

        DefaultOptionId = Options.FirstOrDefault(option => option.Position == defaultPosition)?.Id
            ?? Options.FirstOrDefault()?.Id;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public ControllerType ControllerType { get; private set; }
    public string Name { get; private set; } = null!;
    public string ControllerSide { get; private set; } = null!;
    public int DisplayOrder { get; private set; }
    // Parts without a default option are drafts managed through the admin catalog.
    public Guid? DefaultOptionId { get; private set; }
    public Guid Version { get; private set; }
    public IReadOnlyList<PartOption> Options => options.OrderBy(option => option.Position).ToArray();

    private void Add(PartOption option)
    {
        option.Attach(this, options.Count == 0 ? 0 : options.Max(item => item.Position) + 1);
        options.Add(option);
    }

    public PartOption Set(
        Guid? id,
        string name,
        decimal price,
        int stock,
        bool visible,
        Image? thumbnail)
    {
        PartOption option;
        if (id is null)
        {
            option = new PartOption(Guid.NewGuid(), name, price, stock, visible,
                "var(--color-swatch-default)", thumbnail);
            Add(option);
        }
        else
        {
            option = options.FirstOrDefault(item => item.Id == id)
                ?? throw new DomainNotFoundException("Controller option not found.");
            option.Update(name, price, stock, visible, thumbnail);
        }

        Version = Guid.NewGuid();
        return option;
    }

    public PartOption Reserve(
        int index,
        int quantity)
    {
        return Reserve(Options.ElementAtOrDefault(index), quantity);
    }

    public PartOption Reserve(
        Guid optionId,
        int quantity)
    {
        return Reserve(options.FirstOrDefault(option => option.Id == optionId), quantity);
    }

    private PartOption Reserve(
        PartOption? selected,
        int quantity)
    {
        if (selected is null)
            throw new BusinessRuleException("A selected controller option is invalid.");
        if (quantity <= 0)
            throw new BusinessRuleException("The quantity must be greater than zero.");

        selected.Reserve(quantity);
        Version = Guid.NewGuid();
        return selected;
    }
}
