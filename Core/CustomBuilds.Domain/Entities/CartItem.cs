using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Domain.Entities;

public sealed class CartItem
{
    private CartItem() { }

    public CartItem(Accessory accessory, int quantity)
    {
        Type = ItemType.Accessory;
        Accessory = accessory;
        AccessoryId = accessory.Id;
        SetQuantity(quantity);
    }

    public CartItem(ControllerDesign design, int quantity)
    {
        Type = ItemType.Design;
        Design = design;
        DesignId = design.Id;
        SetQuantity(quantity);
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public ItemType Type { get; private set; }
    public Cart Cart { get; private set; } = null!;
    public Guid CartId { get; private set; }
    public Guid? AccessoryId { get; private set; }
    public Accessory? Accessory { get; private set; }
    public Guid? DesignId { get; private set; }
    public ControllerDesign? Design { get; private set; }
    public int Quantity { get; private set; }

    public void SetQuantity(int quantity)
    {
        if (quantity is < 1 or > 99)
        {
            throw new BusinessRuleException("Enter a quantity from 1 to 99.");
        }

        Quantity = quantity;
    }

    internal bool Matches(CartItem item)
    {
        if (Type != item.Type)
        {
            return false;
        }

        if (Type == ItemType.Accessory)
        {
            return AccessoryId == item.AccessoryId;
        }

        return Design is { } design && item.Design is { } other
            && design.ControllerId == other.ControllerId
            && design.PartOptions.Select(option => option.Id).ToHashSet()
                .SetEquals(other.PartOptions.Select(option => option.Id));
    }
}
