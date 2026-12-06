using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Features.Accounts.DTOs;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using CustomBuilds.Api.Controllers;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Api.Hubs;
using CustomBuilds.Api.Middlewares;
using CustomBuilds.Api.Validation;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.Accessories.DTOs;
using CustomBuilds.Application.Features.Carts.DTOs;
using CustomBuilds.Application.Features.Designs.Queries.GetDesign;
using CustomBuilds.Application.Features.Notifications.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.ExtensionMethods;
using CustomBuilds.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;
using IConnectionMultiplexer = StackExchange.Redis.IConnectionMultiplexer;

namespace CustomBuilds.Application.Tests;

public sealed class MutationResponseTests
{
    [Fact]
    public async Task ItemWritesReturnOnlyAcknowledgementsOverHttp()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddApiServices().AddApplicationServices().AddPersistenceServices(builder.Configuration);
        builder.Services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection).ReplaceService<IModelCustomizer, SqliteTestModelCustomizer>());
        var redis = Environment.GetEnvironmentVariable("CUSTOMBUILDS_TEST_REDIS");
        builder.Configuration["ConnectionStrings:Redis"] = redis ?? "localhost";
        builder.Configuration["Redis:InstanceName"] = $"custombuilds:test:{Guid.NewGuid():N}:";
        builder.Configuration["Redis:AbsoluteExpiration"] = "00:02:00";
        builder.Configuration["Redis:SlidingExpiration"] = "00:01:00";
        builder.Services.AddInfrastructureServices(builder.Configuration);

        if (redis is null)
        {
            // Exercise the same serialization path without requiring a Redis server in the regular test suite.
            builder.Services.RemoveAll<IDistributedCache>();
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSingleton(Mock.Of<IConnectionMultiplexer>());
        }

        const string uploadedImageUrl = "https://example.test/replacement.webp";
        var images = new Mock<ICloudinaryService>();
        images.Setup(storage => storage.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream _, string id, CancellationToken _) => (id, uploadedImageUrl));
        builder.Services.AddSingleton(images.Object);
        builder.Services.AddControllers().AddApplicationPart(typeof(CartController).Assembly);
        builder.Services.AddAuthorization();

        var accountId = Guid.NewGuid();
        var directory = new Mock<IUsersService>();
        directory.Setup(service => service.FindIdsByContact(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string term, CancellationToken _) => term == "buyer" ? [accountId] : []);
        directory.Setup(service => service.FindMany(It.IsAny<Guid[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, AccountProfile>());
        builder.Services.AddSingleton(directory.Object);
        var received = new List<NotificationDto>();
        var recipient = new Mock<IHub>();
        var requestAccessor = new HttpContextAccessor();
        var sentAfterCommit = false;
        builder.Services.AddSingleton<IHttpContextAccessor>(requestAccessor);
        recipient.Setup(client => client.NewNotification(It.IsAny<NotificationDto>()))
            .Callback((NotificationDto notification) =>
            {
                var db = requestAccessor.HttpContext?.RequestServices.GetRequiredService<ApplicationDbContext>();
                sentAfterCommit = db is not null && db.Database.CurrentTransaction is null;
                received.Add(notification);
            })
            .Returns(Task.CompletedTask);
        var clients = new Mock<IHubClients<IHub>>();
        clients.Setup(hub => hub.User(accountId.ToString("D"))).Returns(recipient.Object);
        var hub = new Mock<IHubContext<NotificationHub, IHub>>();
        hub.SetupGet(context => context.Clients).Returns(clients.Object);
        builder.Services.AddSingleton(hub.Object);

        await using var app = builder.Build();
        var controller = new CustomBuilds.Domain.Entities.Controller { Name = "Xbox", Type = ControllerType.Xbox };
        var option = new PartOption(Guid.NewGuid(), "White", 1, 20, true, "white", null);
        var part = new ControllerPart(controller.Type, "xbox:Shell", [option]);
        var design = new ControllerDesign { ControllerId = controller.Id, Name = "White", Description = "Shell" };
        design.SelectOptions([option]);
        var frontLayer = new Image("test/layer", "https://example.test/layer.webp");
        option.SetLayerImages(frontLayer, null);
        var accessory = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Grip", AccessoryTestData.Category("Grip"), 4, null, "");
        var order = new Order(accountId, "Amman", false, []);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
            db.AddRange(controller, part, design, accessory, order);
            await db.SaveChangesAsync();
        }

        var testKey = Guid.NewGuid().ToString();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.Use(async (context, next) =>
        {
            if (context.Request.Headers["X-Test-Key"] != testKey)
            {
                context.Response.StatusCode = 403;
                return;
            }
            var currentAccount = Guid.TryParse(context.Request.Headers["X-Test-Account"], out var testAccount)
                ? testAccount
                : accountId;
            context.User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, currentAccount.ToString()),
                new Claim(ClaimTypes.Role, StoreRoles.Admin)], "integration-test"));
            await next();
        });
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();
        using var client = new HttpClient(new HttpClientHandler { UseCookies = false })
        {
            BaseAddress = new Uri(app.Urls.Single())
        };
        client.DefaultRequestHeaders.Add("X-Test-Key", testKey);
        client.DefaultRequestHeaders.Add("X-CustomBuilds-Request", "1");

        async Task<JsonElement> Write(HttpMethod method, string url, object body)
        {
            using var request = new HttpRequestMessage(method, url) { Content = body as HttpContent ?? JsonContent.Create(body) };
            using var response = await client.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{method} {url}: {response.StatusCode} {json}");
            if (url == "/api/cart/items")
            {
                Assert.False(response.Headers.Contains("Set-Cookie"));
            }
            return JsonSerializer.Deserialize<JsonElement>(json);
        }

        var priceUrl = "/api/controllers/xbox";
        var designUrl = $"/api/designs/{design.Id}";
        var originalDesign = await client.GetFromJsonAsync<JsonElement>(designUrl);
        Assert.Equal(controller.BasePrice + 1m, originalDesign.GetProperty("price").GetDecimal());

        var designQuery = new GetDesignQuery(design.Id, IncludeUnpublished: true);
        var initialKey = $"{designQuery.Prefix}:{Guid.Empty:N}:{designQuery.Key()}";
        var storedResponses = app.Services.GetRequiredService<IDistributedCache>();
        Assert.NotNull(await storedResponses.GetAsync(initialKey));

        var price = new { controller.Version, BasePrice = 75 };
        Assert.NotEqual(controller.Version, (await Write(HttpMethod.Put, priceUrl, price)).GetGuid());
        if (redis is not null)
            Assert.Null(await storedResponses.GetAsync(initialKey));

        using var stale = await client.PutAsJsonAsync(priceUrl, price);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var updatedPrice = await client.GetFromJsonAsync<JsonElement>(priceUrl);
        Assert.Equal(controller.Id, updatedPrice.GetProperty("id").GetGuid());
        Assert.Equal(75m, updatedPrice.GetProperty("basePrice").GetDecimal());

        var repricedDesign = await client.GetFromJsonAsync<JsonElement>(designUrl);
        Assert.Equal(76m, repricedDesign.GetProperty("price").GetDecimal());

        MultipartFormDataContent PartForm(int imageLength, string contentType = "image/webp")
        {
            var form = Form(("PartId", part.Id.ToString()), ("Version", part.Version.ToString()),
                ("Id", option.Id.ToString()), ("Option.Name", "Blue"), ("Option.Price", "2"),
                ("Option.Stock", "5"), ("Option.Visible", "true"));
            AddImage(form, "Option.Thumbnail", imageLength, contentType);
            return form;
        }

        using var tooLarge = await client.PutAsync("/api/controller-parts", PartForm((int)ImageSizeAttribute.MaxBytes + 1));
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        using var empty = await client.PutAsync("/api/controller-parts", PartForm(0));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        using var unsupported = await client.PutAsync("/api/controller-parts", PartForm(3, "text/plain"));
        Assert.Equal(HttpStatusCode.BadRequest, unsupported.StatusCode);
        images.Verify(storage => storage.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

        var changed = await Write(HttpMethod.Put, "/api/controller-parts", PartForm((int)ImageSizeAttribute.MaxBytes));
        AssertFields(changed, "version", "id", "position", "thumbnail");
        Assert.Equal(uploadedImageUrl, changed.GetProperty("thumbnail").GetString());

        var studio = await client.GetFromJsonAsync<JsonElement>("/api/controller-parts/studio/xbox");
        Assert.Equal(part.Id, Assert.Single(studio.EnumerateArray()).GetProperty("id").GetGuid());

        var controllers = await client.GetFromJsonAsync<JsonElement>("/api/controllers");
        Assert.Contains(controllers.EnumerateArray(), row => row.GetProperty("id").GetGuid() == controller.Id);

        var newPart = new { ControllerId = controller.Id, Name = "Paddle mount", Side = "Rear", DisplayOrder = 20 };
        var createdPart = await Write(HttpMethod.Post, "/api/controller-parts", newPart);
        var createdPartId = createdPart.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, createdPartId);
        Assert.Equal("Rear", createdPart.GetProperty("side").GetString());
        Assert.Empty(createdPart.GetProperty("options").EnumerateArray());

        using var duplicate = await client.PostAsJsonAsync("/api/controller-parts", newPart);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var unknownController = await client.PostAsJsonAsync("/api/controller-parts",
            new { ControllerId = Guid.NewGuid(), newPart.Name, newPart.Side, newPart.DisplayOrder });
        Assert.Equal(HttpStatusCode.NotFound, unknownController.StatusCode);

        var updatedStudio = await client.GetFromJsonAsync<JsonElement>("/api/controller-parts/studio/xbox");
        Assert.Contains(updatedStudio.EnumerateArray(), row => row.GetProperty("id").GetGuid() == createdPartId);

        var selectedOptions = await client.GetFromJsonAsync<JsonElement>(
            $"/api/controller-parts/options/selected/{design.Id}");
        Assert.Equal("Blue", Assert.Single(selectedOptions.EnumerateArray()).GetProperty("name").GetString());

        var lowStock = await client.GetFromJsonAsync<JsonElement>("/api/controller-parts/low-stock");
        Assert.Equal(1, lowStock.GetProperty("totalCount").GetInt32());
        Assert.Equal(5, Assert.Single(lowStock.GetProperty("data").EnumerateArray()).GetProperty("stock").GetInt32());

        var createOption = Form(("PartId", part.Id.ToString()), ("Version", changed.GetProperty("version").GetString()!),
            ("Option.Name", "Green"), ("Option.Price", "3"), ("Option.Stock", "20"), ("Option.Visible", "true"));
        AddImage(createOption, "Option.Thumbnail", 3, "image/webp");
        var createdOption = await Write(HttpMethod.Put, "/api/controller-parts", createOption);
        var createdOptionId = createdOption.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, createdOptionId);
        Assert.NotEqual(option.Id, createdOptionId);
        Assert.Equal(uploadedImageUrl, createdOption.GetProperty("thumbnail").GetString());
        var savedOptions = await client.GetFromJsonAsync<JsonElement>($"/api/controller-parts/options?partId={part.Id}");
        Assert.Contains(savedOptions.GetProperty("data").EnumerateArray(), row =>
            row.GetProperty("id").GetGuid() == createdOptionId && row.GetProperty("thumbnail").GetString() == uploadedImageUrl);

        using var removedUploadRoute = await client.PostAsync("/api/images", Form());
        Assert.Equal(HttpStatusCode.NotFound, removedUploadRoute.StatusCode);

        var newDesignVersion = (await Write(HttpMethod.Put, designUrl, new {
            design.Version, name = "Blue", description = "Updated", published = true, selected = true
        })).GetGuid();
        var savedDesign = await client.GetFromJsonAsync<JsonElement>(designUrl);
        Assert.Equal(newDesignVersion, savedDesign.GetProperty("version").GetGuid());
        var designOption = Assert.Single(savedDesign.GetProperty("preview").GetProperty("options").EnumerateArray());
        AssertFields(designOption, "id", "part", "position", "frontImage", "rearImage");
        Assert.Equal(option.Id, designOption.GetProperty("id").GetGuid());
        Assert.Equal(frontLayer.Url, designOption.GetProperty("frontImage").GetString());
        Assert.False(savedDesign.TryGetProperty("image", out _));
        Assert.False(savedDesign.TryGetProperty("layers", out _));
        using var removedPreview = await client.GetAsync($"{designUrl}/preview");
        Assert.Equal(HttpStatusCode.NotFound, removedPreview.StatusCode);

        var accessoryUrl = $"/api/accessories/{accessory.Id}";
        var editAccessory = Form(("Version", accessory.Version.ToString()),
            ("Product.Platform", ((int)ControllerType.PS5).ToString()), ("Product.Name", "Grip"),
            ("Product.Category", "Grip"), ("Product.Price", "5"));
        var accessoryVersion = (await Write(HttpMethod.Put, accessoryUrl, editAccessory)).GetProperty("version").GetGuid();

        var createAccessory = Form(("Platform", ((int)ControllerType.PS5).ToString()),
            ("Name", "Spare sleeve"), ("Category", "Sleeves"), ("Price", "7.50"));
        AddImage(createAccessory, "Image", 3, "image/webp");
        var createdAccessory = await Write(HttpMethod.Post, "/api/accessories", createAccessory);
        var savedAccessory = await client.GetFromJsonAsync<AccessoryDto>(
            $"/api/accessories/{createdAccessory.GetProperty("id").GetGuid()}");
        Assert.Equal(uploadedImageUrl, savedAccessory!.Image);
        Assert.Equal(7.50m, savedAccessory.Price);
        var createdAccessoryUrl = $"/api/accessories/{savedAccessory.Id}";
        var keepAccessoryImage = Form(("Version", savedAccessory.Version.ToString()),
            ("Product.Platform", ((int)ControllerType.PS5).ToString()), ("Product.Name", "Spare sleeve"),
            ("Product.Category", "Sleeves"), ("Product.Price", "7.50"));
        var keptImage = await Write(HttpMethod.Put, createdAccessoryUrl, keepAccessoryImage);
        Assert.Equal(uploadedImageUrl, keptImage.GetProperty("image").GetString());

        var removeAccessoryImage = Form(("Version", keptImage.GetProperty("version").GetString()!),
            ("Product.Platform", ((int)ControllerType.PS5).ToString()), ("Product.Name", "Spare sleeve"),
            ("Product.Category", "Sleeves"), ("Product.Price", "7.50"), ("Product.RemoveImage", "true"));
        var removedImage = await Write(HttpMethod.Put, createdAccessoryUrl, removeAccessoryImage);
        Assert.Equal("", removedImage.GetProperty("image").GetString());
        images.Verify(storage => storage.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(3));

        var enabledVersion = (await Write(HttpMethod.Patch, accessoryUrl + "/availability",
            new { version = accessoryVersion, enabled = true })).GetGuid();
        Assert.NotEqual(accessoryVersion, enabledVersion);

        var add = new { accessoryId = accessory.Id, quantity = 1 };
        var line = await Write(HttpMethod.Post, "/api/cart/items", add);
        var merged = await Write(HttpMethod.Post, "/api/cart/items", add);
        AssertFields(line, "key", "qty", "price");
        AssertFields(merged, "key", "qty", "price");
        Assert.Equal(line.GetProperty("key").GetGuid(), merged.GetProperty("key").GetGuid());
        Assert.Equal(2, merged.GetProperty("qty").GetInt32());
        var activeCart = await client.GetFromJsonAsync<CartPageDto>("/api/cart?sectionSize=1");
        Assert.True(Assert.Single(activeCart!.Data).Enabled);
        Assert.Equal(10m, activeCart.Subtotal);
        Assert.Equal(2, activeCart.ItemCount);

        client.DefaultRequestHeaders.Add("X-Test-Account", Guid.NewGuid().ToString());
        var otherCart = await client.GetFromJsonAsync<CartPageDto>("/api/cart?sectionSize=1");
        Assert.Empty(otherCart!.Data);
        using var foreignUpdate = await client.PutAsJsonAsync(
            $"/api/cart/items/{line.GetProperty("key").GetGuid()}", new { quantity = 0 });
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Account");

        var catalog = await client.GetFromJsonAsync<LazyResponseDTO<AccessoryDto>>("/api/accessories?search=Grip");
        Assert.Equal(2, Assert.Single(catalog!.Data).InCartQty);
        using var oldRecommendations = await client.GetAsync("/api/cart/accessories");
        Assert.Equal(HttpStatusCode.NotFound, oldRecommendations.StatusCode);

        var disabledVersion = (await Write(HttpMethod.Patch, accessoryUrl + "/availability",
            new { version = enabledVersion, enabled = false })).GetGuid();
        var second = new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Travel case", AccessoryTestData.Category("Cases"), 9m, null, "");
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Accessories.Add(second);
            await db.SaveChangesAsync();
        }
        var caseLine = await Write(HttpMethod.Post, "/api/cart/items", new { accessoryId = second.Id, quantity = 1 });

        var disabledCart = await client.GetFromJsonAsync<CartPageDto>("/api/cart?sectionSize=1&search=travel");
        Assert.Equal(second.Id, Assert.Single(disabledCart!.Data).Id);
        Assert.Equal(1, disabledCart.TotalCount);
        Assert.Equal(19m, disabledCart.Subtotal);
        Assert.Equal(3, disabledCart.ItemCount);
        Assert.Equal(1, disabledCart.UnavailableCount);
        var pageTwo = await client.GetFromJsonAsync<CartPageDto>("/api/cart?taken=1&sectionSize=1");
        Assert.Equal(2, pageTwo!.TotalCount);
        Assert.Single(pageTwo.Data);
        Assert.Equal(19m, pageTwo.Subtotal);

        using var obsolete = await client.GetAsync("/api/accessories/availability");
        Assert.Equal(HttpStatusCode.NotFound, obsolete.StatusCode);
        using var unavailable = await client.PostAsJsonAsync("/api/orders/checkout", new { address = "Amman" });
        Assert.Equal(HttpStatusCode.Conflict, unavailable.StatusCode);
        await Write(HttpMethod.Patch, accessoryUrl + "/availability", new { version = disabledVersion, enabled = true });

        using var removeCase = await client.PutAsJsonAsync($"/api/cart/items/{caseLine.GetProperty("key").GetGuid()}", new { quantity = 0 });
        Assert.Equal(HttpStatusCode.NoContent, removeCase.StatusCode);

        foreach (var quantity in new[] { 3, 0 })
        {
            using var response = await client.PutAsJsonAsync($"/api/cart/items/{line.GetProperty("key").GetGuid()}", new { quantity });
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        }

        var fulfillmentUrl = $"/api/orders/{order.Id}/fulfillment";
        Assert.NotEqual(order.Version, (await Write(HttpMethod.Patch, fulfillmentUrl,
            new { order.Version, stage = 1 })).GetGuid());
        var sent = Assert.Single(received);
        Assert.True(sentAfterCommit);
        Assert.Equal(order.Id, sent.OrderId);
        Assert.Equal(OrderStatus.Preparing, sent.Status);
        Assert.False(sent.IsRead);

        using var conflicting = await client.PatchAsJsonAsync(fulfillmentUrl, new { order.Version, stage = 1 });
        Assert.Equal(HttpStatusCode.Conflict, conflicting.StatusCode);
        Assert.Single(received);

        const string notificationsUrl = "/api/notifications?taken=0&sectionSize=1";
        var page = await client.GetFromJsonAsync<LazyResponseDTO<NotificationDto>>(notificationsUrl);
        Assert.Equal(sent, Assert.Single(Assert.IsType<LazyResponseDTO<NotificationDto>>(page).Data));

        var otherAccountId = Guid.NewGuid();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var otherOrder = new Order(otherAccountId, "Zarqa private address", false, []);
            db.AddRange(otherOrder, new Notification(otherOrder), new Notification(order));
            await db.SaveChangesAsync();
        }

        var before = await client.GetFromJsonAsync<LazyResponseDTO<NotificationDto>>(notificationsUrl);
        Assert.Equal(2, before!.TotalCount);
        Assert.False(Assert.Single(before.Data).IsRead);
        const string readUrl = "/api/notifications/read";
        using var marked = await client.PatchAsync(readUrl, content: null);
        Assert.Equal(HttpStatusCode.NoContent, marked.StatusCode);

        var after = await client.GetFromJsonAsync<LazyResponseDTO<NotificationDto>>("/api/notifications?sectionSize=2");
        Assert.Equal(2, after!.Data.Length);
        Assert.All(after.Data, notification => Assert.True(notification.IsRead));

        client.DefaultRequestHeaders.Add("X-Test-Account", otherAccountId.ToString());
        var otherPage = await client.GetFromJsonAsync<LazyResponseDTO<NotificationDto>>(notificationsUrl);
        Assert.False(Assert.Single(otherPage!.Data).IsRead);
        client.DefaultRequestHeaders.Remove("X-Test-Account");

        await Write(HttpMethod.Post, "/api/cart/items", add);
        await Write(HttpMethod.Post, "/api/cart/items", new { accessoryId = second.Id, quantity = 3 });

        var combinedCart = await client.GetFromJsonAsync<CartPageDto>("/api/cart");
        Assert.Equal(2, combinedCart!.TotalCount);
        Assert.Equal(4, combinedCart.ItemCount);

        var mergedItem = await Write(HttpMethod.Post, "/api/cart/items", new { accessoryId = second.Id, quantity = 1 });
        Assert.Equal(4, mergedItem.GetProperty("qty").GetInt32());
        using var checkout = await client.PostAsJsonAsync("/api/orders/checkout", new { address = "Amman" });
        Assert.Equal(HttpStatusCode.Created, checkout.StatusCode);

        var checkedOutCart = await client.GetFromJsonAsync<CartPageDto>("/api/cart");
        Assert.Empty(checkedOutCart!.Data);
        Assert.Equal(0, checkedOutCart.ItemCount);

        using var emptyCheckout = await client.PostAsJsonAsync("/api/orders/checkout", new { address = "Amman" });
        Assert.Equal(HttpStatusCode.BadRequest, emptyCheckout.StatusCode);

        const string catalogUrl = "/api/designs?platform=xbox";
        var beforePurchase = await client.GetFromJsonAsync<JsonElement>(catalogUrl);
        var beforeDesign = Assert.Single(beforePurchase.GetProperty("data").EnumerateArray());
        Assert.True(beforeDesign.GetProperty("available").GetBoolean());
        Assert.Equal(77m, beforeDesign.GetProperty("price").GetDecimal());

        const string totalsUrl = "/api/orders/admin/stage-totals";
        var totalsBefore = await client.GetFromJsonAsync<JsonElement>(totalsUrl);
        await Write(HttpMethod.Post, "/api/cart/items", new {
            platform = ControllerType.Xbox, selectedPartIds = new[] { option.Id }, quantity = 5
        });
        var designCart = await client.GetFromJsonAsync<JsonElement>("/api/cart");
        var cartItem = Assert.Single(designCart.GetProperty("data").EnumerateArray());
        Assert.True(JsonElement.DeepEquals(beforeDesign.GetProperty("preview"), cartItem.GetProperty("preview")));
        Assert.Equal(77m, cartItem.GetProperty("price").GetDecimal());
        Assert.Equal(385m, designCart.GetProperty("subtotal").GetDecimal());
        await Write(HttpMethod.Post, "/api/orders/checkout", new { address = "Irbid" });

        var afterPurchase = await client.GetFromJsonAsync<JsonElement>(catalogUrl);
        Assert.False(Assert.Single(afterPurchase.GetProperty("data").EnumerateArray()).GetProperty("available").GetBoolean());
        var stockAfter = await client.GetFromJsonAsync<JsonElement>("/api/controller-parts/low-stock");
        Assert.Equal(0, Assert.Single(stockAfter.GetProperty("data").EnumerateArray()).GetProperty("stock").GetInt32());
        var totalsAfter = await client.GetFromJsonAsync<JsonElement>(totalsUrl);
        Assert.Equal(totalsBefore.EnumerateArray().Sum(row => row.GetProperty("count").GetInt32()) + 1,
            totalsAfter.EnumerateArray().Sum(row => row.GetProperty("count").GetInt32()));

        var shopperOrders = await client.GetFromJsonAsync<LazyResponseDTO<OrderDto>>("/api/orders?sectionSize=100");
        Assert.Contains(shopperOrders!.Data, item => item.Id == order.Id);
        Assert.DoesNotContain(shopperOrders.Data, item => item.Address == "Zarqa private address");

        var scopedSearch = await client.GetFromJsonAsync<LazyResponseDTO<OrderDto>>(
            $"/api/orders/admin?accountId={otherAccountId}&search=Grip");
        Assert.Empty(scopedSearch!.Data);
        var scopedContact = await client.GetFromJsonAsync<LazyResponseDTO<OrderDto>>(
            $"/api/orders/admin?accountId={otherAccountId}&search=buyer");
        Assert.Empty(scopedContact!.Data);
        var accountOnly = await client.GetFromJsonAsync<LazyResponseDTO<OrderDto>>(
            $"/api/orders/admin?accountId={otherAccountId}");
        Assert.Equal("Zarqa private address", Assert.Single(accountOnly!.Data).Address);

        const string addressesUrl = "/api/orders/shipping-addresses?sectionSize=1";
        var latestAddress = await client.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>(addressesUrl);
        Assert.Equal(2, latestAddress!.TotalCount);
        Assert.Equal("Irbid", Assert.Single(latestAddress.Data).Text);
        var previousAddress = await client.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>(addressesUrl + "&taken=1");
        var amman = Assert.Single(previousAddress!.Data);
        Assert.Equal("Amman", amman.Text);

        var disableAddressUrl = $"/api/orders/shipping-addresses/{amman.Id}/disable";
        client.DefaultRequestHeaders.Add("X-Test-Account", otherAccountId.ToString());
        var otherAddresses = await client.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>(addressesUrl);
        Assert.Equal(1, otherAddresses!.TotalCount);
        Assert.Equal("Zarqa private address", Assert.Single(otherAddresses.Data).Text);
        using var foreignDisable = await client.PatchAsync(disableAddressUrl, content: null);
        Assert.Equal(HttpStatusCode.NotFound, foreignDisable.StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-Account");

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Orders.AddRange(Enumerable.Range(1, 4).Select(number => new Order(accountId, $"Saved address {number}", false, [])));
            await db.SaveChangesAsync();
        }

        await Write(HttpMethod.Post, "/api/cart/items", add);
        using var addressLimit = await client.PostAsJsonAsync("/api/orders/checkout", new { address = "New address" });
        Assert.Equal(HttpStatusCode.Conflict, addressLimit.StatusCode);
        var reused = await Write(HttpMethod.Post, "/api/orders/checkout", new { address = "Amman" });
        Assert.Equal("Amman", reused.GetProperty("address").GetString());

        using var disabled = await client.PatchAsync(disableAddressUrl, content: null);
        Assert.Equal(HttpStatusCode.NoContent, disabled.StatusCode);
        var remainingAddresses = await client.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>("/api/orders/shipping-addresses?sectionSize=6");
        Assert.Equal(5, remainingAddresses!.TotalCount);
        Assert.DoesNotContain(remainingAddresses.Data, address => address.Id == amman.Id || address.Text == amman.Text);
        var oldOrder = await client.GetFromJsonAsync<JsonElement>($"/api/orders/{order.Id}");
        Assert.Equal("Amman", oldOrder.GetProperty("address").GetString());

        await Write(HttpMethod.Post, "/api/cart/items", add);
        await Write(HttpMethod.Post, "/api/orders/checkout", new { address = "New address" });
        var latestAfterDisable = await client.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>(addressesUrl);
        Assert.Equal(6, latestAfterDisable!.TotalCount);
        Assert.Equal("New address", Assert.Single(latestAfterDisable.Data).Text);
    }

    private static MultipartFormDataContent Form(params (string Name, string Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
            form.Add(new StringContent(value), name);

        return form;
    }

    private static void AddImage(MultipartFormDataContent form, string name, int length, string contentType)
    {
        var image = new ByteArrayContent(new byte[length]);
        image.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(image, name, "test.webp");
    }

    private static void AssertFields(JsonElement value, params string[] expected)
    {
        Assert.Equal(expected.Order(), value.EnumerateObject().Select(property => property.Name).Order());
    }
}
