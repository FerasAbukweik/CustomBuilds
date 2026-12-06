using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Persistence.ExtensionMethods;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.Import;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class CatalogImageImportTests
{
    [Fact]
    public async Task ImportPreservesStorefrontImagesWithoutCreatingDuplicates()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        await using var provider = new ServiceCollection().AddApplicationServices()
            .AddPersistenceServices(new ConfigurationBuilder().Build())
            .AddSingleton(db)
            .AddSingleton(Mock.Of<IRequestCache>())
            .AddSingleton(new Mock<ICloudinaryService>(MockBehavior.Strict).Object)
            .BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var import = scope.ServiceProvider.GetRequiredService<CatalogImageImport>();
        Assert.True(await import.RunAsync() > 0);
        Assert.Equal(0, await import.RunAsync());

        Assert.True(await db.Images.AnyAsync(image => image.PublicId.StartsWith("custombuilds/site/")));
    }
}
