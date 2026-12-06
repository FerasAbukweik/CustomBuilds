namespace CustomBuilds.Domain.Entities;

public sealed class OrderLine
{
    private OrderLine() { }

    public OrderLine(Accessory accessory, int quantity)
    {
        Type = ItemType.Accessory;
        Accessory = accessory;
        AccessoryId = accessory.Id;
        ItemPrice = accessory.Price;
        Qty = quantity;
    }

    public OrderLine(
        ControllerDesign design,
        decimal itemPrice,
        int quantity)
    {
        Type = ItemType.Design;
        Design = design;
        DesignId = design.Id;
        ItemPrice = itemPrice;
        Qty = quantity;
    }

    public Guid Key { get; private set; } = Guid.NewGuid();
    public Guid OrderId { get; private set; }
    public ItemType Type { get; private set; }
    public Guid? AccessoryId { get; private set; }
    public Accessory? Accessory { get; private set; }
    public Guid? DesignId { get; private set; }
    public ControllerDesign? Design { get; private set; }
    public decimal ItemPrice { get; private set; }
    public int Qty { get; private set; }

    internal void Attach(Guid orderId)
    {
        OrderId = orderId;
    }
}
