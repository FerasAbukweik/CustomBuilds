using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

public sealed class AccessoryRepository(ApplicationDbContext db) : Repository<Accessory>(db), IAccessoryRepository
{
    public override Task<Accessory?> Find(Guid key, CancellationToken ct = default)
    {
        return Context.Accessories.SingleOrDefaultAsync(item => item.Id == key, ct);
    }

    public Task<LazyResponseDTO<AccessoryCatalogItem>> List(
        ILazyRequest page,
        ControllerType? platform = null,
        string? search = null,
        bool includeDisabled = false,
        Guid? accountId = null,
        CancellationToken ct = default)
    {
        var items = Filter(item => (includeDisabled || item.Enabled) && (platform == null || item.ControllerType == platform)
                && (string.IsNullOrEmpty(search) || item.Name.ToLower().Contains(search)
                    || item.Category.Name.ToLower().Contains(search)),
            includes: [item => item.ProductImage, item => item.Category],
            orderBy: item => item.Name,
            thenBy: [item => item.Id]);
        var cartItems = Context.CartItems.Where(line =>
            line.Cart.AccountId == accountId);

        return items.Select(item => new AccessoryCatalogItem(item,
            accountId != null
                ? cartItems.Where(line => line.AccessoryId == item.Id).Sum(line => line.Quantity)
                : 0))
            .ReadPageAsync(page, ct);
    }
}
