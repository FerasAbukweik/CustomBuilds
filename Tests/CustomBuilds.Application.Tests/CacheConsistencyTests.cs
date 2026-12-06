using System.Collections.Concurrent;
using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.Accessories.Queries.ListAccessories;
using CustomBuilds.Application.Features.ControllerParts.Commands.UpdateControllerPrice;
using CustomBuilds.Application.Features.ControllerParts.DTOs;
using CustomBuilds.Application.Features.ControllerParts.Queries.GetControllerPrice;
using CustomBuilds.Application.Features.ControllerParts.Queries.ListPartOptions;
using CustomBuilds.Application.Features.ControllerParts.Queries.ListSelectedPartOptions;
using CustomBuilds.Application.Features.Designs.Queries.GetDesign;
using CustomBuilds.Application.Features.Designs.Queries.ListDesigns;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.ExtensionMethods;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class CacheConsistencyTests
{
    [Fact]
    public async Task LateCacheFillAndFailedRedisCleanupCannotRestoreTheOldPrice()
    {
        var cache = new Mock<IRequestCache>();
        var entries = new ConcurrentDictionary<string, ControllerPriceDto>();
        var readOldPrice = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseReader = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        cache.Setup(store => store.Get<ControllerPriceDto?>(It.IsAny<string>()))
            .Returns((string key) =>
                Task.FromResult((entries.TryGetValue(key, out var price), price)));
        cache.Setup(store => store.Set(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ControllerPriceDto?>(), null, null))
            .Returns(async (string group, string key, ControllerPriceDto value, int? absolute, int? sliding) =>
            {
                if (value.BasePrice == 50)
                {
                    readOldPrice.TrySetResult();
                    await releaseReader.Task.WaitAsync(TimeSpan.FromSeconds(10));
                }

                entries[$"{group}:{key}"] = value;
            });
        cache.Setup(store => store.RemoveByPrefix(It.IsAny<string>())).ThrowsAsync(new TimeoutException());

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection().AddApplicationServices()
            .AddPersistenceServices(new ConfigurationBuilder().Build());
        services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddSingleton(cache.Object);

        await using var provider = services.BuildServiceProvider();
        await using var reader = provider.CreateAsyncScope();
        var db = reader.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        var controller = new Controller { Type = ControllerType.Xbox, Name = "Xbox", BasePrice = 50m };
        db.Controllers.Add(controller);
        await db.SaveChangesAsync();

        var prices = new GetControllerPriceQuery(controller.Type);
        var mediator = reader.ServiceProvider.GetRequiredService<IMediator>();
        var inFlight = mediator.Send(prices);
        await readOldPrice.Task.WaitAsync(TimeSpan.FromSeconds(10));

        async Task ChangePrice(decimal amount, bool commit)
        {
            await using var writer = provider.CreateAsyncScope();
            var commands = writer.ServiceProvider.GetRequiredService<IMediator>();
            var transaction = writer.ServiceProvider.GetRequiredService<IUnitOfWork<ApplicationDbContext>>();

            await transaction.Begin(async ct =>
            {
                await commands.Send(new UpdateControllerPriceCommand(controller.Type, controller.Version, amount), ct);
                if (commit)
                {
                    await transaction.Commit(ct);
                    return;
                }

                // A transactional read sees its own data and must never publish it to Redis.
                await writer.ServiceProvider.GetRequiredService<ApplicationDbContext>().SaveChangesAsync(ct);
                Assert.Equal(amount, (await commands.Send(prices, ct))!.BasePrice);
                await transaction.Rollback(ct);
            });
        }

        try
        {
            await ChangePrice(55m, commit: false);
            cache.Verify(store => store.RemoveByPrefix(It.IsAny<string>()), Times.Never);
            var versions = reader.ServiceProvider.GetRequiredService<ICacheGroupVersions>();
            Assert.Equal(Guid.Empty, await versions.GetCommittedVersion(CacheGroups.ControllerPrices));

            await ChangePrice(70m, commit: true);
            Assert.Equal(70m, (await mediator.Send(prices))!.BasePrice);
        }
        finally
        {
            releaseReader.TrySetResult();
        }

        Assert.Equal(50m, (await inFlight)!.BasePrice);
        Assert.Equal(70m, (await mediator.Send(prices))!.BasePrice);
        Assert.Equal(2, entries.Count);
        cache.Verify(store => store.Set(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ControllerPriceDto?>(), null, null), Times.Exactly(2));
    }

    [Fact]
    public void SharedCatalogKeysDistinguishVisibilityPlatformPageAndOptionFilters()
    {
        var page = new LazyRequestDTO();
        var id = Guid.NewGuid();
        var other = Guid.NewGuid();
        var designs = new ListDesignsQuery(page, ControllerType.Xbox, false);
        Assert.NotEqual(designs.Key(), (designs with { Admin = true }).Key());
        Assert.NotEqual(designs.Key(), (designs with { Platform = ControllerType.PS5 }).Key());
        Assert.NotEqual(designs.Key(), (designs with { Page = page with { Taken = 1 } }).Key());
        Assert.False((designs with { Search = "red" }).ShouldCache);
        Assert.NotEqual(new GetDesignQuery(id, false).Key(), new GetDesignQuery(id, true).Key());

        var options = new ListPartOptionsQuery(id, page);
        Assert.NotEqual(options.Key(), (options with { IncludeHidden = true }).Key());
        Assert.NotEqual(options.Key(), (options with { Position = 0 }).Key());
        var selected = new ListSelectedPartOptionsQuery(id, false);
        Assert.NotEqual(selected.Key(), (selected with { IsAdmin = true }).Key());
        Assert.NotEqual(selected.Key(), (selected with { DesignId = other }).Key());

        var accessories = new ListAccessoriesQuery(page);
        Assert.NotEqual(accessories.Key(), (accessories with { IncludeDisabled = true }).Key());
        Assert.False((accessories with { AccountId = id }).ShouldCache);
    }
}
