using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public sealed class CartRepository(ApplicationDbContext db) : Repository<Cart>(db), ICartRepository
{
    public Task<Cart?> FindCart(
        Guid accountId,
        Guid itemId,
        CancellationToken ct = default)
    {
        var carts = Context.Carts.IgnoreAutoIncludes()
            .Where(cart => cart.AccountId == accountId && cart.Items.Any(item => item.Id == itemId));

        return WithItems(carts, itemId).SingleOrDefaultAsync(ct);
    }

    public Task<Cart?> FindByAccount(
        Guid accountId,
        CancellationToken ct = default)
    {
        var carts = Context.Carts.IgnoreAutoIncludes()
            .Where(cart => cart.AccountId == accountId);

        return WithItems(carts).SingleOrDefaultAsync(ct);
    }

    public async Task<CartPageDto> ReadPage(
        Guid accountId,
        ILazyRequest page,
        string? search = null,
        CancellationToken ct = default)
    {
        var items = ForAccount(accountId).AsNoTracking().Select(item => new
        {
            Item = item,
            Matches = string.IsNullOrEmpty(search)
                || (item.Type == ItemType.Accessory &&
                    (item.Accessory!.Name.ToLower().Contains(search)
                        || item.Accessory.Category.Name.ToLower().Contains(search)))
                || (item.Type == ItemType.Design &&
                    (item.Design!.Name.ToLower().Contains(search)
                        || item.Design.PartOptions.Any(option => option.Name.ToLower().Contains(search))))
        });

        var totals = items.GroupBy(row => row.Item.Cart.AccountId).Select(group => new
        {
            AccountId = group.Key,
            TotalCount = group.Count(row => row.Matches),
            ItemCount = group.Sum(row => row.Item.Quantity),
            UnavailableCount = group.Count(row => row.Item.Accessory != null && !row.Item.Accessory.Enabled),
            BaseSubtotal = group.Sum(row => row.Item.Quantity * (row.Item.Type == ItemType.Accessory
                ? row.Item.Accessory!.Price : row.Item.Design!.Controller.BasePrice)),
            OptionsSubtotal = group.Sum(row => row.Item.Quantity * row.Item.Design!.PartOptions
                .Sum(option => option.Price))
        });

        var section = WithDetails(items.Where(row => row.Matches).Select(row => row.Item)
            .OrderBy(item => item.Id).Skip(page.Taken).Take(page.SectionSize));

        // Keep the summary even when the requested page is empty.
        var rows = await (
            from total in totals
            join item in section on total.AccountId equals item.Cart.AccountId into pageItems
            from item in pageItems.DefaultIfEmpty()
            orderby item.Id
            select new { Total = total, Item = item }
        ).AsSingleQuery().ToArrayAsync(ct);

        if (rows.Length == 0)
        {
            return new CartPageDto();
        }

        var summary = rows[0].Total;
        return new CartPageDto
        {
            TotalCount = summary.TotalCount,
            ItemCount = summary.ItemCount,
            UnavailableCount = summary.UnavailableCount,
            Subtotal = summary.BaseSubtotal + summary.OptionsSubtotal,
            Data = rows.Where(row => row.Item is not null).Select(row => row.Item.ToDto()).ToArray()
        };
    }

    public Task<CheckoutCartItem[]> ListForCheckout(
        Guid accountId,
        CancellationToken ct = default)
    {
        var items = ForAccount(accountId).OrderBy(item => item.Id);

        return WithDetails(items).Include(item => item.Cart)
            .Select(item => new CheckoutCartItem(item,
                Context.ControllerParts.Count(part => item.Design != null && part.ControllerType == item.Design.Controller.Type && part.DefaultOptionId != null)))
            .AsSingleQuery().ToArrayAsync(ct);
    }

    private IQueryable<CartItem> ForAccount(Guid accountId)
    {
        return Context.CartItems.IgnoreAutoIncludes()
            .Where(item => item.Cart.AccountId == accountId);
    }

    private static IQueryable<Cart> WithItems(
        IQueryable<Cart> carts,
        Guid? itemId = null)
    {
        return carts
            .Include(cart => cart.Items.Where(item => itemId == null || item.Id == itemId))
                .ThenInclude(item => item.Design)
                .ThenInclude(design => design!.PartOptions).ThenInclude(option => option.Part)
            .Include(cart => cart.Items.Where(item => itemId == null || item.Id == itemId))
                .ThenInclude(item => item.Accessory)
            .AsSingleQuery();
    }

    private static IQueryable<CartItem> WithDetails(IQueryable<CartItem> items)
    {
        return items.Include(item => item.Accessory).ThenInclude(accessory => accessory!.Category)
            .Include(item => item.Accessory).ThenInclude(accessory => accessory!.ProductImage)
            .Include(item => item.Design).ThenInclude(design => design!.Controller)
            .Include(item => item.Design).ThenInclude(design => design!.PartOptions).ThenInclude(option => option.Part)
            .Include(item => item.Design).ThenInclude(design => design!.PartOptions).ThenInclude(option => option.FrontImage)
            .Include(item => item.Design).ThenInclude(design => design!.PartOptions).ThenInclude(option => option.RearImage);
    }
}
