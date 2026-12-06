using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Security;
using CustomBuilds.Security.ExtensionMethods;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace CustomBuilds.Application.Tests;

public sealed class AccountRoleTests
{
    [Fact]
    public async Task RegistrationGetsTheSeededUserRoleWithoutAdminCredentials()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AdminSeed:Email"] = "",
            ["AdminSeed:Password"] = ""
        });
        builder.Services.AddSecurityServices(builder.Configuration);
        builder.Services.RemoveAll<IDbContextOptionsConfiguration<ApplicationSecurityDbContext>>();
        builder.Services.AddDbContext<ApplicationSecurityDbContext>(options => options.UseSqlite(connection));
        var tokens = new Mock<ITokensService>();
        tokens.Setup(service => service.Issue(It.IsAny<SessionAccountDto>()))
            .Returns((SessionAccountDto account) => new AccountDto(account.Id, account.Email));
        builder.Services.AddSingleton(tokens.Object);

        await using var app = builder.Build();
        await using (var setup = app.Services.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ApplicationSecurityDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        await app.SeedAdminAsync();
        await app.SeedAdminAsync();

        await using var scope = app.Services.CreateAsyncScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var account = await auth.Register("shopper@example.test", "0791234567", "shopper", "password123");
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationSecurityDbContext>();
        var roleId = await dbContext.Roles.Where(role => role.Name == StoreRoles.User).Select(role => role.Id).SingleAsync();
        var assigned = await dbContext.UserRoles.Where(link => link.UserId == account.Id).SingleAsync();

        Assert.Equal(roleId, assigned.RoleId);
        tokens.Verify(service => service.Issue(It.Is<SessionAccountDto>(session =>
            session.Id == account.Id && session.Roles.Length == 1 && session.Roles[0] == StoreRoles.User)), Times.Once);
    }
}
