using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Api.Filters;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Application.Utilities.Transactions;
using CustomBuilds.Infrastructure.Transactions;
using CustomBuilds.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class TransactionalFilterTests
{
    [Theory]
    [InlineData(200)]
    [InlineData(409)]
    public async Task SkipsCommitAndRollbackWhenThereIsNoActiveTransaction(int status)
    {
        var unitOfWork = new Mock<IUnitOfWork<ApplicationDbContext>>();
        unitOfWork.Setup(work => work.Begin(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task> operation, CancellationToken ct) => operation(ct));
        using var services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<ApplicationDbContext>(options => options.UseSqlite("Data Source=:memory:"))
            .AddSingleton(unitOfWork.Object)
            .BuildServiceProvider();
        var filter = new TransactionalAttribute();
        var http = new DefaultHttpContext { RequestServices = services };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
        var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        await filter.OnActionExecutionAsync(context, () => Task.FromResult(
            new ActionExecutedContext(action, [], context.Controller) { Result = new StatusCodeResult(status) }));

        unitOfWork.Verify(work => work.Commit(It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(work => work.Rollback(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(201, false, false, true)]
    [InlineData(409, false, false, false)]
    [InlineData(200, true, false, false)]
    [InlineData(401, false, false, false)]
    [InlineData(401, false, true, true)]
    public async Task CommitsOnlyAllowedResultsAndRollsBackPreviouslySavedChanges(
        int status,
        bool fault,
        bool commitOnUnauthorized,
        bool committed)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = new ServiceCollection().AddLogging()
            .AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection))
            .AddScoped<StoreCommitCallbacks>()
            .AddScoped<IUnitOfWork<ApplicationDbContext>, EfUnitOfWork<ApplicationDbContext>>().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        var unitOfWork = services.GetRequiredService<IUnitOfWork<ApplicationDbContext>>();
        var filter = new TransactionalAttribute<ApplicationDbContext>(commitOnUnauthorized);
        var http = new DefaultHttpContext { RequestServices = services };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
        var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());

        var afterCommitCalled = false;
        var afterRollbackCalled = false;
        async Task<ActionExecutedContext> Execute()
        {
            db.Accessories.Add(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Case", AccessoryTestData.Category("Cases"), 12m, null, null));
            await db.SaveChangesAsync();
            services.GetRequiredService<StoreCommitCallbacks>().Add(() =>
            {
                afterCommitCalled = true;
                return Task.CompletedTask;
            });
            services.GetRequiredService<StoreCommitCallbacks>().OnRollback(() =>
            {
                afterRollbackCalled = true;
                return Task.CompletedTask;
            });
            Assert.False(afterCommitCalled);

            db.Accessories.Add(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Grip", AccessoryTestData.Category("Grips"), 8m, null, null));
            return new ActionExecutedContext(action, [], context.Controller)
            {
                Exception = fault ? new InvalidOperationException("Unexpected error after save.") : null,
                Result = new StatusCodeResult(status)
            };
        }

        await filter.OnActionExecutionAsync(context, Execute);

        Assert.Null(db.Database.CurrentTransaction);
        Assert.Equal(committed, afterCommitCalled);
        Assert.Equal(!committed, afterRollbackCalled);
        if (!committed)
            Assert.Empty(db.ChangeTracker.Entries());

        Assert.Equal(committed ? 2 : 0, await db.Accessories.CountAsync());
    }

    [Fact]
    public async Task ManualRollbackClearsSavedChangesAndAllowsAnotherTransaction()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = new ServiceCollection().AddLogging()
            .AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection))
            .AddScoped<StoreCommitCallbacks>()
            .AddScoped<IUnitOfWork<ApplicationDbContext>, EfUnitOfWork<ApplicationDbContext>>().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork<ApplicationDbContext>>();
        await db.Database.EnsureCreatedAsync();

        await unitOfWork.Begin(async ct =>
        {
            db.Accessories.Add(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Case", AccessoryTestData.Category("Cases"), 12m, null, null));
            await db.SaveChangesAsync();
            await unitOfWork.Rollback(ct);
        });

        Assert.False(unitOfWork.HasActiveTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.False(await db.Accessories.AnyAsync());

        var failure = new InvalidOperationException("The operation failed.");
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.Begin(async ct =>
        {
            Assert.True(unitOfWork.HasActiveTransaction);
            db.Accessories.Add(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Stand", AccessoryTestData.Category("Stands"), 10m, null, null));
            await db.SaveChangesAsync(ct);
            throw failure;
        }));

        Assert.Same(failure, thrown);
        Assert.False(unitOfWork.HasActiveTransaction);
        Assert.False(await db.Accessories.AnyAsync());

        await unitOfWork.Begin(async ct =>
        {
            db.Accessories.Add(new Accessory(Guid.NewGuid(), AccessoryTestData.Platform, "Grip", AccessoryTestData.Category("Grips"), 8m, null, null));
            await unitOfWork.Commit(ct);
        });
        Assert.Equal(1, await db.Accessories.CountAsync());
    }
}
