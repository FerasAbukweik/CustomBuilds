using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.Accessories.Commands;
using CustomBuilds.Application.Features.Accessories.Commands.CreateAccessory;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Features.Accessories.Queries.ListAccessories;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Application.Utilities.Transactions;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.ExtensionMethods;
using CustomBuilds.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class CatalogPipelineTests
{
    [Fact]
    public async Task PublicCatalogResolvesDecoratorsAndExecutesTheRealHandler()
    {
        var repository = new Mock<IAccessoryRepository>();
        var page = new LazyRequestDTO();
        repository.Setup(x => x.List(page, null, null, false, null, CancellationToken.None))
            .ReturnsAsync(new LazyResponseDTO<AccessoryCatalogItem>(1, [new(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Carry Case", AccessoryTestData.Category("Cases"), 29m, null, null), 0)]));
        var cache = new Mock<IRequestCache>();
        var query = new ListAccessoriesQuery(page);
        var version = Guid.NewGuid();
        var versions = new Mock<ICacheGroupVersions>();
        versions.Setup(store => store.GetCommittedVersion(CacheGroups.Accessories, default)).ReturnsAsync(version);
        var key = $"{CacheGroups.Accessories}:{version:N}:{query.Key()}";
        cache.SetupSequence(x => x.Get<LazyResponseDTO<AccessoryDto>>(key))
            .ReturnsAsync((false, null))
            .ReturnsAsync((true, new LazyResponseDTO<AccessoryDto>(0, [])));
        await using var services = new ServiceCollection()
            .AddSingleton(repository.Object).AddSingleton(cache.Object).AddSingleton(versions.Object)
            .AddApplicationServices().BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var items = await mediator.Send(query, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));

        items.Data.Should().ContainSingle().Which.Name.Should().Be("Carry Case");
        var cached = await mediator.Send(query, CancellationToken.None);
        cached.Data.Should().BeEmpty();

        cache.Verify(x => x.Get<LazyResponseDTO<AccessoryDto>>(key), Times.Exactly(2));
        cache.Verify(x => x.Set(CacheGroups.Accessories, $"{version:N}:{query.Key()}", items, null, null), Times.Once);
        repository.Verify(x => x.List(page, null, null, false, null, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task CatalogQuantitiesComeFromTheCurrentCartOnly()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var disabled = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Hidden case", AccessoryTestData.Category("Cases"), 9m, null, null);
        disabled.SetAvailability(false);
        var stand = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Display stand", AccessoryTestData.Category("Stands"), 5m, null, null);
        var carryCase = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Carry case", AccessoryTestData.Category("Cases"), 9m, null, null);
        db.Accessories.AddRange(disabled, stand, carryCase);
        var shopper = Guid.NewGuid();
        var cart = new Cart(shopper);
        cart.AddItem(new CartItem(stand, 2));
        db.Add(cart);

        db.Orders.AddRange(
            new Order(shopper, "1 Main Street", false, [new(carryCase, 1)]),
            new Order(Guid.NewGuid(), "2 Main Street", false, [new(stand, 1)]));
        await db.SaveChangesAsync();

        var repository = new AccessoryRepository(db);
        var page = new LazyRequestDTO { SectionSize = 1 };
        var first = await repository.List(page, accountId: shopper);
        var second = await repository.List(page with { Taken = 1 }, accountId: shopper);
        var other = await repository.List(page with { Taken = 1 }, accountId: Guid.NewGuid());
        var guest = await repository.List(page with { Taken = 1 });

        Assert.Equal(2, first.TotalCount);
        var outsideCart = Assert.Single(first.Data);
        Assert.Equal(carryCase.Id, outsideCart.Accessory.Id);
        Assert.Equal(0, outsideCart.InCartQty);

        var inCart = Assert.Single(second.Data);
        Assert.Equal(stand.Id, inCart.Accessory.Id);
        Assert.Equal(2, inCart.InCartQty);
        Assert.Equal(0, Assert.Single(other.Data).InCartQty);
        Assert.Equal(0, Assert.Single(guest.Data).InCartQty);
    }

    [Fact]
    public async Task AdminCatalogSearchBypassesTheCacheAndRespectsVisibility()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var disabled = new Accessory(Guid.Parse("b0000000-0000-0000-0000-000000000000"), AccessoryTestData.Platform, "Travel", AccessoryTestData.Category("Cases"), 9m, null, null);
        disabled.SetAvailability(false);
        var available = new Accessory(Guid.Parse("a0000000-0000-0000-0000-000000000000"), AccessoryTestData.Platform, "Travel", AccessoryTestData.Category("Cases"), 10m, null, null);
        db.Accessories.AddRange(disabled, available,
            new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Display stand", AccessoryTestData.Category("Stands"), 5m, null, null));
        await db.SaveChangesAsync();

        await using var services = new ServiceCollection()
            .AddPersistenceServices(new ConfigurationBuilder().Build())
            .AddSingleton(db)
            .AddSingleton(Mock.Of<IRequestCache>())
            .AddApplicationServices().BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var page = new LazyRequestDTO { SectionSize = 1 };
        var query = new ListAccessoriesQuery(page, Search: " CASES ", IncludeDisabled: true);

        var first = await mediator.Send(query, CancellationToken.None);
        Assert.Equal(2, first.TotalCount);
        Assert.Equal(available.Id, Assert.Single(first.Data).Id);

        var publicResults = await mediator.Send(query with { IncludeDisabled = false });
        Assert.Equal(available.Id, Assert.Single(publicResults.Data).Id);
        Assert.Equal(1, publicResults.TotalCount);

        var second = await mediator.Send(query with { Page = page with { Taken = 1, SectionSize = 2 } }, CancellationToken.None);
        Assert.Equal(2, second.TotalCount);
        Assert.Equal(disabled.Id, Assert.Single(second.Data).Id);
        Assert.False(second.Data[0].Enabled);

        var pastEnd = await mediator.Send(query with { Page = page with { Taken = 2 } }, CancellationToken.None);
        Assert.Equal(2, pastEnd.TotalCount);
        Assert.Empty(pastEnd.Data);

        var legacy = await mediator.Send(new ListAccessoriesQuery(new LazyRequestDTO(), IncludeDisabled: true), CancellationToken.None);
        Assert.Equal(3, legacy.TotalCount);
        Assert.Equal(3, legacy.Data.Length);
    }

    [Fact]
    public async Task CatalogWritesQueueInvalidationUntilCommit()
    {
        var repository = new Mock<IAccessoryRepository>();
        var cache = new Mock<IRequestCache>();
        var versions = new Mock<ICacheGroupVersions>();
        var categories = new Mock<IAccessoryCategoryRepository>();
        categories.Setup(repo => repo.GetOrAdd("Cases", default)).ReturnsAsync(AccessoryTestData.Category("Cases"));
        await using var services = new ServiceCollection()
            .AddApplicationServices()
            .AddSingleton(repository.Object).AddSingleton(cache.Object)
            .AddSingleton(versions.Object)
            .AddSingleton(Mock.Of<IImageService>())
            .AddSingleton(categories.Object)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var command = new CreateAccessoryCommand(new AccessoryValues(AccessoryTestData.Platform, "Carry Case", "Cases", 29m, null));

        await mediator.Send(command, CancellationToken.None);

        versions.Verify(x => x.MarkChanged(CacheGroups.Accessories), Times.Once);
        cache.Verify(x => x.RemoveByPrefix(CacheGroups.Accessories + ":"), Times.Never);
        await scope.ServiceProvider.GetRequiredService<StoreCommitCallbacks>().Run();
        cache.Verify(x => x.RemoveByPrefix(CacheGroups.Accessories + ":"), Times.Once);
    }
}
