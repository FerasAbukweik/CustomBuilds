using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Domain.Entities;

public sealed class Order
{
    private readonly List<OrderLine> items = [];
    private Order() { }

    public Order(
        Guid accountId,
        string address,
        bool express,
        OrderLine[] items) : this(accountId, new Address(address), express, items)
    {
    }

    public Order(
        Guid accountId,
        Address address,
        bool express,
        OrderLine[] items)
    {
        Id = Guid.NewGuid();
        AccountId = accountId;
        ShippingAddress = address;
        AddressId = ShippingAddress.Id;
        Delivery = express ? 8m : 0m;
        PlacedAt = DateTimeOffset.UtcNow;

        for (var index = 0; index < items.Length; index++)
        {
            items[index].Attach(Id);
            this.items.Add(items[index]);
        }

        Total = items.Sum(item => item.Qty * item.ItemPrice) + Delivery;
        Version = Guid.NewGuid();
    }

    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid AddressId { get; private set; }
    public Address ShippingAddress { get; private set; } = null!;
    public string? Currency { get; private set; } = "JOD";
    public decimal Delivery { get; private set; }
    public decimal Total { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public OrderStatus Status { get; private set; }
    public string? Carrier { get; private set; }
    public string? TrackingNumber { get; private set; }
    public Guid Version { get; private set; }

    public IReadOnlyList<OrderLine> Items => items.OrderBy(item => item.Key).ToArray();

    public void Advance(
        OrderStatus stage,
        string? carrier,
        string? trackingNumber)
    {
        if ((Status, stage) is not ((OrderStatus.Placed, OrderStatus.Preparing)
            or (OrderStatus.Preparing, OrderStatus.Shipped)
            or (OrderStatus.Shipped, OrderStatus.Delivered)))
            throw new DomainConflictException("The order cannot move to that stage.");
        if (stage == OrderStatus.Shipped)
        {
            if (string.IsNullOrWhiteSpace(carrier) || string.IsNullOrWhiteSpace(trackingNumber))
                throw new BusinessRuleException("Enter a carrier and tracking number.");

            Carrier = carrier.Trim();
            TrackingNumber = trackingNumber.Trim();
        }

        Status = stage;
        Version = Guid.NewGuid();
    }
}
