using System.Net;
using System.Net.Http.Json;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Customers.DTOs;
using CustomBuilds.Application.Features.Orders.DTOs;
using CustomBuilds.Domain.Entities;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class OrdersControllerTests(OrdersApiFixture api) : IClassFixture<OrdersApiFixture>
{
    private const string Orders = "/api/orders";

    [Theory]
    [InlineData("GET", "", false)]
    [InlineData("GET", "/{id}", false)]
    [InlineData("GET", "/shipping-addresses", false)]
    [InlineData("PATCH", "/shipping-addresses/{id}/disable", false)]
    [InlineData("POST", "/checkout", false)]
    [InlineData("GET", "/admin", true)]
    [InlineData("GET", "/customers", true)]
    [InlineData("GET", "/admin/overview", true)]
    [InlineData("GET", "/admin/stage-totals", true)]
    [InlineData("PATCH", "/{id}/fulfillment", true)]
    public async Task RoutesRequireAuthenticationAndAdminWhereApplicable(string method, string path, bool adminOnly)
    {
        using var client = api.CreateClient();
        var url = Orders + path.Replace("{id}", Guid.NewGuid().ToString());
        using var anonymousRequest = new HttpRequestMessage(new HttpMethod(method), url);
        using var anonymous = await client.SendAsync(anonymousRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        if (adminOnly)
        {
            await api.Register(client);
            using var shopperRequest = new HttpRequestMessage(new HttpMethod(method), url);
            using var shopper = await client.SendAsync(shopperRequest);
            Assert.Equal(HttpStatusCode.Forbidden, shopper.StatusCode);
        }
    }

    [Fact]
    public async Task CheckoutAndSavedAddressesAreScopedToTheSignedInShopper()
    {
        using var buyer = api.CreateClient();
        using var other = api.CreateClient();
        await api.Register(buyer);
        await api.Register(other);
        await AddToCart(buyer);

        using var invalid = await buyer.PostAsJsonAsync(Orders + "/checkout", new { address = " " });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var empty = await other.PostAsJsonAsync(Orders + "/checkout", new { address = "Other address" });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        const string address = "Amman test address";
        var order = await Checkout(buyer, address);
        Assert.Equal(33m, order.Total);
        Assert.Equal(12.50m, Assert.Single(order.Items).ItemPrice);

        using var repeated = await buyer.PostAsJsonAsync(Orders + "/checkout", new { address });
        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);

        using var details = await buyer.GetAsync($"{Orders}/{order.Id}");
        details.EnsureSuccessStatusCode();
        Assert.True(details.Headers.CacheControl?.NoStore);
        Assert.Equal(order.Id, (await details.Content.ReadFromJsonAsync<OrderDto>())!.Id);

        using var foreign = await other.GetAsync($"{Orders}/{order.Id}");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        var hiddenOrders = await other.GetFromJsonAsync<LazyResponseDTO<OrderDto>>($"{Orders}?search={order.Id}");
        Assert.Equal(0, hiddenOrders!.TotalCount);

        var saved = await buyer.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>(Orders + "/shipping-addresses");
        var addressId = Assert.Single(saved!.Data).Id;
        var hiddenAddresses = await other.GetFromJsonAsync<LazyResponseDTO<ShippingAddressDto>>(Orders + "/shipping-addresses");
        Assert.Empty(hiddenAddresses!.Data);

        var disable = $"{Orders}/shipping-addresses/{addressId}/disable";
        using var foreignDisable = await other.PatchAsync(disable, null);
        Assert.Equal(HttpStatusCode.NotFound, foreignDisable.StatusCode);
        using var disabled = await buyer.PatchAsync(disable, null);
        Assert.Equal(HttpStatusCode.NoContent, disabled.StatusCode);
        var history = await buyer.GetFromJsonAsync<OrderDto>($"{Orders}/{order.Id}");
        Assert.Equal(address, history!.Address);
    }

    [Fact]
    public async Task ConcurrentCheckoutsCreateOneOrderForTheCart()
    {
        using var buyer = api.CreateClient();
        await api.Register(buyer);
        await AddToCart(buyer);

        var input = new { address = "Concurrent checkout" };
        var first = buyer.PostAsJsonAsync(Orders + "/checkout", input);
        var second = buyer.PostAsJsonAsync(Orders + "/checkout", input);
        using var firstResult = await first;
        using var secondResult = await second;
        var statuses = new[] { firstResult.StatusCode, secondResult.StatusCode };

        Assert.Single(statuses, status => status == HttpStatusCode.Created);
        Assert.Single(statuses, status => status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict);
        var orders = await buyer.GetFromJsonAsync<LazyResponseDTO<OrderDto>>(Orders);
        Assert.Equal(1, orders!.TotalCount);
        Assert.Equal(25m, Assert.Single(orders.Data).Total);
    }

    [Fact]
    public async Task AdminCanFindAnOrderAndAdvanceItOnlyThroughValidStages()
    {
        using var buyer = api.CreateClient();
        using var admin = api.CreateClient();
        var account = await api.Register(buyer);
        await api.LoginAdmin(admin);
        await AddToCart(buyer);
        var order = await Checkout(buyer, "Irbid test address");

        var search = await admin.GetFromJsonAsync<LazyResponseDTO<OrderDto>>($"{Orders}/admin?accountId={account.Id}&search={order.Id}");
        Assert.Equal(order.Id, Assert.Single(search!.Data).Id);
        var customers = await admin.GetFromJsonAsync<LazyResponseDTO<CustomerDto>>(Orders + "/customers?sectionSize=100");
        Assert.Contains(customers!.Data, customer => customer.Id == account.Id && customer.OrderIds.Contains(order.Id));

        var from = order.PlacedAt.UtcDateTime.Date;
        var overview = await admin.GetFromJsonAsync<OrderOverviewDTO>($"{Orders}/admin/overview?from={from:yyyy-MM-dd}&to={from.AddDays(1):yyyy-MM-dd}");
        Assert.Contains(overview!.Metrics, metric => metric.PlacedAt == order.PlacedAt && metric.Total == order.Total && metric.Units == 2);
        var past = await admin.GetFromJsonAsync<OrderOverviewDTO>($"{Orders}/admin/overview?from={from.AddDays(-2):yyyy-MM-dd}&to={from.AddDays(-1):yyyy-MM-dd}");
        Assert.Empty(past!.Metrics);
        Assert.True(past.Queued >= 1);
        Assert.Equal(overview.Queued, past.Queued);
        var totals = await admin.GetFromJsonAsync<OrderStageTotalDTO[]>(Orders + "/admin/stage-totals");
        Assert.Contains(totals!, row => row.Stage == OrderStatus.Placed && row.Count >= 1);

        var url = $"{Orders}/{order.Id}/fulfillment";
        using var skipped = await admin.PatchAsJsonAsync(url, new { order.Version, stage = OrderStatus.Delivered });
        Assert.Equal(HttpStatusCode.Conflict, skipped.StatusCode);
        using var preparing = await admin.PatchAsJsonAsync(url, new { order.Version, stage = OrderStatus.Preparing });
        preparing.EnsureSuccessStatusCode();
        var version = await preparing.Content.ReadFromJsonAsync<Guid>();

        using var stale = await admin.PatchAsJsonAsync(url, new { order.Version, stage = OrderStatus.Shipped, carrier = "Test", trackingNumber = "CB123" });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var missingTracking = await admin.PatchAsJsonAsync(url, new { version, stage = OrderStatus.Shipped });
        Assert.Equal(HttpStatusCode.BadRequest, missingTracking.StatusCode);
        using var shipped = await admin.PatchAsJsonAsync(url, new { version, stage = OrderStatus.Shipped, carrier = "Test", trackingNumber = "CB123" });
        shipped.EnsureSuccessStatusCode();
        using var delivered = await admin.PatchAsJsonAsync(url, new { version = await shipped.Content.ReadFromJsonAsync<Guid>(), stage = OrderStatus.Delivered });
        delivered.EnsureSuccessStatusCode();
        var result = await buyer.GetFromJsonAsync<OrderDto>($"{Orders}/{order.Id}");
        Assert.Equal(OrderStatus.Delivered, result!.Stage);
        Assert.Equal("CB123", result.TrackingNumber);
    }

    [Fact]
    public async Task InvalidReportDatesAndPagingReturnBadRequest()
    {
        using var admin = api.CreateClient();
        await api.LoginAdmin(admin);
        foreach (var suffix in new[] { "?sectionSize=0", "/admin?taken=-1", "/customers?sectionSize=101",
            "/shipping-addresses?sectionSize=0", "/admin/overview?from=2026-01-03&to=2026-01-01",
            "/admin/overview?from=2026-01-01&to=2026-03-01", "/admin/overview?to=0001-01-02" })
        {
            using var result = await admin.GetAsync(Orders + suffix);
            Assert.True(result.StatusCode == HttpStatusCode.BadRequest, $"{suffix} returned {result.StatusCode}");
        }
    }

    [Fact]
    public async Task CheckoutRequiresTheBrowserRequestHeader()
    {
        using var buyer = api.CreateClient();
        await api.Register(buyer);
        await AddToCart(buyer);
        buyer.DefaultRequestHeaders.Remove("X-CustomBuilds-Request");

        using var blocked = await buyer.PostAsJsonAsync(Orders + "/checkout", new { address = "Amman" });
        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        buyer.DefaultRequestHeaders.Add("X-CustomBuilds-Request", "1");
        await Checkout(buyer, "Amman");
    }

    private async Task AddToCart(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/cart/items", new { accessoryId = api.AccessoryId, quantity = 2 });
        response.EnsureSuccessStatusCode();
    }

    private static async Task<OrderDto> Checkout(HttpClient client, string address)
    {
        using var response = await client.PostAsJsonAsync(Orders + "/checkout", new { address, express = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = (await response.Content.ReadFromJsonAsync<OrderDto>())!;
        Assert.Equal($"{Orders}/{order.Id}", response.Headers.Location?.AbsolutePath);
        return order;
    }
}
