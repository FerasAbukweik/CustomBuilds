using CustomBuilds.Api.Controllers;
using CustomBuilds.Api.DTOs.Designs;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.Designs.DTOs;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Transactions;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.ExtensionMethods;
using CustomBuilds.Persistence.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class DesignPreviewTests
{
    [Fact]
    public async Task CatalogPageIncludesSelectedLayersAndFullPrice()
    {
        var config = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(config);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var controller = new CustomBuilds.Domain.Entities.Controller { Type = ControllerType.Xbox, Name = "Xbox", BasePrice = 55m };
        var option = new PartOption(Guid.NewGuid(), "Blue", 7.50m, 3, true, "#102050", null);
        var layer = new Image("test/controller-blue", "https://example.test/blue.webp");
        option.SetLayerImages(layer, null);
        var unselected = new PartOption(Guid.NewGuid(), "Red", 14m, 5, true, "#802020", null);
        var part = new ControllerPart(controller.Type, "Front shell", [option, unselected]);
        var publicDesign = new ControllerDesign { ControllerId = controller.Id, Name = "Blue", Description = "Blue finish" };
        publicDesign.SelectOptions([option]);
        var hidden = new ControllerDesign { ControllerId = controller.Id, Name = "Work in progress", Description = "", Published = false };
        db.AddRange(controller, part, publicDesign, hidden);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repository = new ControllerDesignRepository(db);
        var request = new DesignListRequest { SectionSize = 1 };
        var page = await repository.ListCatalog(request, ControllerType.Xbox, admin: false);
        var design = Assert.Single(page.Data);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(62.50m, design.Price);
        Assert.True(design.Available);
        Assert.Equal(ControllerType.Xbox, design.Preview.Platform);
        var selected = Assert.Single(design.Preview.Options);
        Assert.Equal("Front shell", selected.Part);
        Assert.Equal(option.Id, selected.Id);
        Assert.Equal(layer.Url, Assert.Single(design.Preview.Options).FrontImage);

        var selectedOptions = await repository.ListSelectedPartOptions(publicDesign.Id, isAdmin: false);
        Assert.NotNull(selectedOptions);
        var selectedOption = Assert.Single(selectedOptions);
        Assert.Equal(option.Id, selectedOption.Id);
        Assert.Equal(layer.Url, selectedOption.FrontImage);
        Assert.Null(await repository.ListSelectedPartOptions(hidden.Id, isAdmin: false));
        Assert.Empty((await repository.ListSelectedPartOptions(hidden.Id, isAdmin: true))!);

        var next = await repository.ListCatalog(request with { Taken = 1 }, ControllerType.Xbox, admin: false);
        Assert.Empty(next.Data);
        Assert.Equal(1, next.TotalCount);
        Assert.Equal(2, (await repository.ListCatalog(request, ControllerType.Xbox, admin: true)).TotalCount);
    }

    [Fact]
    public async Task PublishReturnsPartLayersAndCleanupDeletesOnlyDetachedImages()
    {
        var config = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite("Data Source=:memory:").Options;
        await using var db = new ApplicationDbContext(config);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        const ControllerType controller = ControllerType.Xbox;
        db.Controllers.Add(new CustomBuilds.Domain.Entities.Controller { Type = controller, Name = "Xbox" });
        var option = new PartOption(Guid.NewGuid(), "White", 0, 5, true, "", null);
        var image = new Image("folder/layer", "https://res.cloudinary.com/example/image/upload/layer.webp");
        option.SetLayerImages(image, null);
        db.Add(new ControllerPart(controller, "xbox:Front shell", [option]));
        await db.SaveChangesAsync();

        var cloudinary = new Mock<ICloudinaryService>(MockBehavior.Strict);
        var callbacks = new StoreCommitCallbacks(NullLogger<StoreCommitCallbacks>.Instance);
        var services = new ServiceCollection().AddLogging().AddApplicationServices()
            .AddPersistenceServices(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build())
            .AddSingleton(db)
            .AddSingleton(callbacks)
            .AddSingleton(cloudinary.Object)
            .AddSingleton(Mock.Of<IRequestCache>());
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var api = new DesignsController(scope.ServiceProvider.GetRequiredService<IMediator>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        var input = new PublishDesignRequest("White", "Preview", ControllerType.Xbox, [option.Id]);
        var published = Assert.IsType<ObjectResult>(await api.Publish(input));
        Assert.Equal(StatusCodes.Status201Created, published.StatusCode);
        var design = Assert.IsType<DesignDto>(published.Value);
        Assert.NotEqual(Guid.Empty, design.Id);
        Assert.Equal(image.Url, Assert.Single(design.Preview.Options).FrontImage);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.Equal(image.Url, Assert.Single((await api.Get(design.Id)).Value!.Preview.Options).FrontImage);

        var images = scope.ServiceProvider.GetRequiredService<IImageService>();
        await images.DeleteUnusedAsync();
        cloudinary.VerifyNoOtherCalls();

        var savedOption = await db.PartOptions.SingleAsync();
        savedOption.SetLayerImages(null, null);
        await db.SaveChangesAsync();

        cloudinary.SetupSequence(service => service.DeleteAsync(image.PublicId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException())
            .Returns(Task.CompletedTask);
        await images.DeleteUnusedAsync();
        Assert.True(await db.Images.AnyAsync(row => row.Id == image.Id));

        await images.DeleteUnusedAsync();
        cloudinary.Verify(service => service.DeleteAsync(image.PublicId, It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.False(await db.Images.AnyAsync(row => row.Id == image.Id));
    }
}
