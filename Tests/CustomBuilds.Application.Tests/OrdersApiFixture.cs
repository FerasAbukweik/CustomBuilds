using System.Net.Http.Json;
using System.Security.Cryptography;
using CustomBuilds.Api.Controllers;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.ExtensionMethods;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Persistence;
using CustomBuilds.Persistence.ExtensionMethods;
using CustomBuilds.Security;
using CustomBuilds.Security.ExtensionMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class OrdersApiFixture : IAsyncLifetime
{
    private const string AdminEmail = "admin@orders.example";
    private readonly string password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    private WebApplication app = null!;
    private SqliteConnection? sqlite;
    private int nextShopper;

    public Guid AccessoryId { get; } = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var config = builder.Configuration;
        config["AdminSeed:Email"] = AdminEmail;
        config["AdminSeed:Password"] = password;
        config["Jwt:Issuer"] = "orders-test";
        config["Jwt:Audience"] = "orders-test";
        config["Jwt:Key"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        config["Jwt:AccessCookie"] = "OrdersTest.Access";
        config["Jwt:RefreshCookie"] = "OrdersTest.Refresh";
        config["Jwt:AccessTokenMinutes"] = "15";
        config["Jwt:RefreshTokenDays"] = "1";

        builder.Services.AddApiServices().AddApplicationServices().AddPersistenceServices(config).AddSecurityServices(config);
        builder.Services.AddControllers().AddApplicationPart(typeof(OrdersController).Assembly);
        builder.Services.AddSingleton(Mock.Of<IRequestCache>());

        if (Environment.GetEnvironmentVariable("CUSTOMBUILDS_TEST_SQLSERVER") is { Length: > 0 } server)
        {
            var database = new SqlConnectionStringBuilder(server) { InitialCatalog = $"CustomBuilds_OrdersTest_{Guid.NewGuid():N}" };
            config["ConnectionStrings:Application"] = database.ConnectionString;
        }
        else
        {
            var connectionString = $"Data Source=orders-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
            sqlite = new SqliteConnection(connectionString);
            await sqlite.OpenAsync();
            builder.Services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            builder.Services.RemoveAll<IDbContextOptionsConfiguration<ApplicationSecurityDbContext>>();
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString).ReplaceService<IModelCustomizer, SqliteTestModelCustomizer>());
            builder.Services.AddDbContext<ApplicationSecurityDbContext>(options => options.UseSqlite(connectionString));
        }

        app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var identity = scope.ServiceProvider.GetRequiredService<ApplicationSecurityDbContext>();
        await store.Database.EnsureCreatedAsync();
        await identity.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();

        store.Accessories.Add(new Accessory(AccessoryId, ControllerType.PS5, "Travel case",
            new AccessoryCategory("Cases"), 12.50m, null, null));
        await store.SaveChangesAsync();

        await app.SeedAdminAsync();
        app.UseApiPipeline();
        await app.StartAsync();
    }

    public HttpClient CreateClient()
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Add("X-CustomBuilds-Request", "1");
        return client;
    }

    public async Task<AccountDto> Register(HttpClient client)
    {
        var number = Interlocked.Increment(ref nextShopper);
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = $"shopper{number}@orders.example", username = $"shopper{number}",
            phone = $"079{number:D7}", password
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountDto>())!;
    }

    public async Task LoginAdmin(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { identifier = AdminEmail, password });
        response.EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await app.StopAsync();
            if (sqlite is null)
            {
                await using var scope = app.Services.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await store.Database.EnsureDeletedAsync();
            }
        }
        finally
        {
            await app.DisposeAsync();
            if (sqlite is not null)
                await sqlite.DisposeAsync();
        }
    }
}
