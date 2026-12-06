using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.ControllerParts.Queries.GetCheckoutBuildQuote;
using CustomBuilds.Application.Features.Orders.Commands.PlaceOrder;
using CustomBuilds.Application.Features.Orders.Queries.GetOrder;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.Repositories;
using CustomBuilds.Persistence.ExtensionMethods;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class PlaceOrderPersistenceTests
{
    [Fact]
    public async Task PricesAndReservesPartsDefinedInTheDatabase()
    {
        var commands = new List<string>();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .LogTo(commands.Add, [Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted])
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var xbox = new Controller { Name = "Xbox", Type = ControllerType.Xbox, BasePrice = 175m };
        db.Controllers.Add(xbox);
        var faceplateDefaultId = Guid.NewGuid();
        var faceplateCustomId = Guid.NewGuid();
        var accentId = Guid.NewGuid();
        var faceplate = new ControllerPart(xbox.Type, "xbox:Faceplate", [
                new PartOption(faceplateDefaultId, "Standard", 0m, 10, true, "", null),
                new PartOption(faceplateCustomId, "Custom finish", 12.50m, 8, true, "", null)
            ], displayOrder: 1);
        var stickBase = new ControllerPart(xbox.Type, "xbox:Thumbstick base", [
                new PartOption(accentId, "Standard base", 2m, 10, true, "", null)
            ], displayOrder: 0);
        db.ControllerParts.AddRange(faceplate, stickBase);
        var design = new ControllerDesign
        {
            ControllerId = xbox.Id,
            Name = "Studio design",
            Description = "Saved controller options"
        };
        var layer = new Image("test/controller-finish", "https://example.test/finish.webp");
        faceplate.Options[1].SetLayerImages(layer, null);
        design.SelectOptions([faceplate.Options[1], stickBase.Options[0]]);
        db.Designs.Add(design);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await using var services = new ServiceCollection()
            .AddLogging()
            .AddApiServices()
            .AddApplicationServices()
            .AddPersistenceServices(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build())
            .AddSingleton(db)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var controllerParts = scope.ServiceProvider.GetRequiredService<IControllerPartRepository>();

        var savedDesign = await db.Designs.AsNoTracking().Include(item => item.PartOptions).Include(item => item.Controller).SingleAsync();
        Assert.Equal(xbox.Type, savedDesign.Controller.Type);
        Assert.Equal(new[] { accentId, faceplateCustomId }.Order(),
            savedDesign.PartOptions.Select(option => option.Id).Order());

        var firstPart = Assert.Single(await controllerParts.FilterAsync(part => part.ControllerType == xbox.Type,
            take: 1, skip: 1, orderBy: part => part.DisplayOrder, orderByDescending: true, ct: CancellationToken.None));
        Assert.Equal("Thumbstick base", firstPart.Name);
        Assert.Empty(firstPart.Options);
        var withOptions = Assert.Single(await controllerParts.FilterAsync(part => part.Id == firstPart.Id,
            [part => part.Options], ct: CancellationToken.None));
        Assert.Single(withOptions.Options);

        commands.Clear();
        var quote = await mediator.Send(new GetCheckoutBuildQuoteQuery(xbox.Type, [faceplateCustomId, accentId]), CancellationToken.None);
        Assert.Single(commands);
        Assert.Equal(189.50m, quote.Price);
        Assert.Equal(xbox.Name, quote.Name);
        Assert.Equal(2, db.ChangeTracker.Entries<PartOption>().Count());
        Assert.DoesNotContain(db.ChangeTracker.Entries<PartOption>(),
            entry => entry.Entity.PartId == faceplate.Id && entry.Entity.Id == faceplateDefaultId);
        Assert.Equal(8, (await db.PartOptions.SingleAsync(option => option.Id == faceplateCustomId)).Stock);

        var ownerId = Guid.NewGuid();
        var cart = new Cart(ownerId);
        cart.AddItem(new CartItem(await db.Designs.SingleAsync(), 2));
        var accessory = new Accessory(Guid.NewGuid(), xbox.Type, "Case", AccessoryTestData.Category("Cases"), 6m, null, "");
        cart.AddItem(new CartItem(accessory, 1));
        db.Add(cart);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var carts = new CartRepository(db);
        commands.Clear();
        var paged = await carts.ReadPage(ownerId, new LazyRequestDTO { SectionSize = 1 });
        Assert.Single(commands);
        Assert.Single(paged.Data);
        Assert.Equal(2, paged.TotalCount);
        Assert.Equal(385m, paged.Subtotal);
        var designPage = await carts.ReadPage(ownerId, new LazyRequestDTO(), "studio");
        Assert.Contains(Assert.Single(designPage.Data).Preview!.Options, option => option.FrontImage == layer.Url);

        commands.Clear();
        var pastEnd = await carts.ReadPage(ownerId, new LazyRequestDTO { Taken = 1, SectionSize = 1 }, "studio");
        Assert.Single(commands);
        Assert.Empty(pastEnd.Data);
        Assert.Equal(1, pastEnd.TotalCount);
        Assert.Equal(385m, pastEnd.Subtotal);
        Assert.Equal(3, pastEnd.ItemCount);

        commands.Clear();
        var rows = await carts.ListForCheckout(ownerId);
        var order = await mediator.Send(new PlaceOrderCommand(ownerId, "1 Test Street", false, rows));
        Assert.Equal(2, commands.Count);
        Assert.Equal(2, rows.Length);
        Assert.Equal(ItemType.Accessory, Assert.Single(rows, row => row.Item.AccessoryId is not null).Item.Type);
        Assert.Equal(ItemType.Design, Assert.Single(rows, row => row.Item.DesignId is not null).Item.Type);
        rows[0].Item.Cart.Clear();
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await mediator.Send(new GetOrderQuery(order.Id, ownerId));
        Assert.NotNull(saved);
        Assert.Null(await mediator.Send(new GetOrderQuery(order.Id, Guid.NewGuid())));

        var line = Assert.Single(saved.Items, item => item.ControllerType != null);
        Assert.Equal(385m, saved.Total);
        Assert.Equal("Studio design", line.Name);
        Assert.Equal(189.50m, line.ItemPrice);
        Assert.Equal(379m, line.Total);
        Assert.Equal(ControllerType.Xbox, line.ControllerType);
        Assert.Contains(line.Layers!, option => option.FrontImage == layer.Url);
        Assert.Equal("Custom finish", line.Details);
        Assert.Equal(6, (await db.PartOptions.SingleAsync(option => option.Id == faceplateCustomId)).Stock);
    }

    [Fact]
    public async Task DeleteAsyncReturnsTheExistingSelectionAndStagesItsRemoval()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var controller = new Controller { Type = ControllerType.Xbox, Name = "Xbox" };
        db.Controllers.Add(controller);
        var design = new ControllerDesign { ControllerId = controller.Id, Name = "Studio", Description = "" };
        db.Designs.Add(design);
        var repository = new SelectedDesignRepository(db);
        var selection = new SelectedDesign { DesignId = design.Id, Name = "Studio" };
        repository.Add(selection);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.Null(await repository.DeleteAsync(Guid.NewGuid(), CancellationToken.None));
        var removed = await repository.DeleteAsync(selection.Id, CancellationToken.None);
        Assert.NotNull(removed);
        Assert.Equal(design.Id, removed.DesignId);
        Assert.Equal(EntityState.Deleted, db.Entry(removed).State);

        await db.SaveChangesAsync();
        Assert.False(await db.SelectedDesigns.AnyAsync());
        Assert.True(await db.Designs.AnyAsync());
    }
}
