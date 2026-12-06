namespace CustomBuilds.Domain.Entities;

public sealed class Notification
{
    private Notification() { }

    public Notification(Order order)
    {
        AccountId = order.AccountId;
        OrderId = order.Id;
        Status = order.Status;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AccountId { get; private set; }
    public Guid OrderId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public bool IsRead { get; private set; }
}
