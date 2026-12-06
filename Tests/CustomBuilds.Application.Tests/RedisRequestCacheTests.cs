using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Features.Accessories.Queries.ListAccessories;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Infrastructure.ExtensionMethods;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using StackExchange.Redis;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class RedisRequestCacheTests
{
    [Fact]
    public void InfrastructureRequiresRedisConfiguration()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        var error = Assert.Throws<InvalidOperationException>(() => services.AddInfrastructureServices(configuration));
        Assert.Contains("ConnectionStrings:Redis", error.Message);
    }

    [Fact]
    public async Task CatalogStillReturnsDatabaseResultsWhenRedisReadsAndWritesTimeOut()
    {
        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Redis"] = "localhost",
            ["Redis:AbsoluteExpiration"] = "00:15:00",
            ["Redis:SlidingExpiration"] = "00:05:00"
        }).Build();
        var page = new LazyRequestDTO();
        var repository = new Mock<IAccessoryRepository>();
        repository.Setup(repo => repo.List(page, null, null, false, null, default))
            .ReturnsAsync(new LazyResponseDTO<AccessoryCatalogItem>(1, [new(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Case", AccessoryTestData.Category("Cases"), 8m, null, null), 0)]));

        var versions = new Mock<ICacheGroupVersions>();
        versions.Setup(store => store.GetCommittedVersion("accessories", default)).ReturnsAsync(Guid.NewGuid());

        var timeout = new RedisTimeoutException("Timed out", CommandStatus.Sent);
        var cache = new Mock<IDistributedCache>();
        cache.Setup(store => store.GetAsync(It.IsAny<string>(), default)).ThrowsAsync(timeout);
        cache.Setup(store => store.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>(), default)).ThrowsAsync(timeout);

        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddApplicationServices()
            .AddInfrastructureServices(settings)
            .AddSingleton(versions.Object)
            .AddSingleton(repository.Object)
            .AddSingleton(cache.Object)
            .AddSingleton(Mock.Of<IConnectionMultiplexer>())
            .BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var catalog = await mediator.Send(new ListAccessoriesQuery(page));

        Assert.Equal("Case", Assert.Single(catalog.Data).Name);
        cache.VerifyAll();
    }
}
