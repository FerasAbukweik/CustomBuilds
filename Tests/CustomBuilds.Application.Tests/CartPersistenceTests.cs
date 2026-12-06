using CustomBuilds.Application.Features.ControllerParts;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class CartPersistenceTests
{
    [Fact]
    public void BuildStockUsesTheMergedQuantityAndSkipsInactiveParts()
    {
        const ControllerType controller = ControllerType.PS5;
        var shell = new ControllerPart(controller, "playstation:Front shell",
            [new(Guid.NewGuid(), "White", 0, 3, true, "", null)]);
        var inactiveBase = new ControllerPart(controller, "playstation:Thumbstick base",
            [new(Guid.NewGuid(), "Standard", 0, 0, false, "", null)]);
        var cart = new Cart(Guid.NewGuid());
        var catalogController = new Controller { Type = controller, Name = "PlayStation" };
        var options = new[] { shell.Options[0], inactiveBase.Options[0] };
        var item = cart.AddItem(new CartItem(ControllerDesign.CreateCartBuild(catalogController, options), 2));
        Assert.True(ControllerBuildOptions.HasStock(item.Design!.PartOptions, item.Quantity));

        var merged = cart.AddItem(new CartItem(ControllerDesign.CreateCartBuild(catalogController, options), 2));
        Assert.Same(item, merged);
        Assert.False(ControllerBuildOptions.HasStock(merged.Design!.PartOptions, merged.Quantity));
    }

    [Fact]
    public async Task CartStoresOneDesignForMatchingBuilds()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        const ControllerType controller = ControllerType.Xbox;
        var catalogController = new Controller { Type = controller, Name = "Xbox" };
        db.Controllers.Add(catalogController);
        var shell = new ControllerPart(controller, "xbox:Front shell", [new(Guid.NewGuid(), "White", 0m, 10, true, "", null)]);
        var buttons = new ControllerPart(controller, "xbox:Buttons", [new(Guid.NewGuid(), "Black", 2m, 10, true, "", null)]);
        db.ControllerParts.AddRange(shell, buttons);

        var ownerId = Guid.NewGuid();
        var cart = new Cart(ownerId);
        cart.AddItem(new CartItem(ControllerDesign.CreateCartBuild(catalogController, [shell.Options[0], buttons.Options[0]]), 1));
        cart.AddItem(new CartItem(ControllerDesign.CreateCartBuild(catalogController, [buttons.Options[0], shell.Options[0]]), 1));
        var carts = new CartRepository(db);
        carts.Add(cart);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.Null(await carts.FindCart(Guid.NewGuid(), cart.Items[0].Id));
        var saved = await carts.FindByAccount(ownerId);
        Assert.NotNull(saved);
        Assert.Equal(ownerId, saved.AccountId);
        var item = Assert.Single(saved.Items);
        Assert.Equal(2, item.Quantity);
        Assert.True(item.Design!.IsCartBuild);
        Assert.Equal(1, await db.Designs.CountAsync());
        var designController = await db.Designs.Where(design => design.Id == item.Design.Id)
            .Select(design => design.Controller.Name).SingleAsync();
        Assert.Equal("Xbox", designController);
        Assert.Equal(2, item.Design!.PartOptions.Count);
        Assert.Equal(catalogController.Id, item.Design!.ControllerId);

        saved.Clear();
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.False(await db.Set<CartItem>().AnyAsync());
        Assert.Equal(2, await db.PartOptions.CountAsync());

        var duplicate = new Cart(ownerId);
        db.Entry(duplicate).Property(row => row.Id).CurrentValue = Guid.NewGuid();
        db.Carts.Add(duplicate);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
