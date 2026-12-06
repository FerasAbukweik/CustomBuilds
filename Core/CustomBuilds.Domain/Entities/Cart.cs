using CustomBuilds.Domain.Exceptions;

namespace CustomBuilds.Domain.Entities;

public sealed class Cart
{
    private Cart() { }

    public Cart(Guid accountId)
    {
        if (accountId == Guid.Empty)
        {
            throw new BusinessRuleException("A cart must belong to an account.");
        }

        // A stable key prevents concurrent first requests from creating two carts.
        Id = accountId;
        AccountId = accountId;
    }

    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public List<CartItem> Items { get; private set; } = [];

    private CartItem? FindMatchingItem(CartItem item)
    {
        return Items.Find(row => row.Matches(item));
    }

    public CartItem AddItem(CartItem item)
    {
        var existing = FindMatchingItem(item);
        if (existing is not null)
        {
            existing.SetQuantity(existing.Quantity + item.Quantity);
        }
        else
        {
            if (Items.Count >= 50)
            {
                throw new BusinessRuleException("A cart can contain up to 50 items.");
            }

            Items.Add(item);
        }

        MarkUpdated();
        return existing ?? item;
    }

    public void RemoveItem(CartItem item)
    {
        Items.Remove(item);
        MarkUpdated();
    }

    public void Clear()
    {
        Items.Clear();
        MarkUpdated();
    }

    public void MarkUpdated()
    {
        Version = Guid.NewGuid();
    }
}
