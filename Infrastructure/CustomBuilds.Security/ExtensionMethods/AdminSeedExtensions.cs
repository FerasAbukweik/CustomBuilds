using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Security.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CustomBuilds.Security.ExtensionMethods;

public static class AdminSeedExtensions
{
    public static async Task SeedAdminAsync(this WebApplication app)
    {
        var settings = app.Services.GetRequiredService<IOptions<AdminSeedOptions>>().Value;
        var email = settings.Email.Trim();
        var hasPassword = !string.IsNullOrWhiteSpace(settings.Password);
        if ((email.Length > 0) != hasPassword)
        {
            throw new InvalidOperationException("Configure both AdminSeed:Email and AdminSeed:Password.");
        }

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<StoreUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<StoreRole>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork<ApplicationSecurityDbContext>>();

        await unitOfWork.Begin(async ct =>
        {
            if (!await roles.RoleExistsAsync(StoreRoles.User))
                EnsureSucceeded(await roles.CreateAsync(new StoreRole { Name = StoreRoles.User }));

            if (hasPassword)
                await SeedConfiguredAdmin(users, roles, email, settings.Password);

            await unitOfWork.Commit(ct);
        }, app.Lifetime.ApplicationStopping);
    }

    private static async Task SeedConfiguredAdmin(
        UserManager<StoreUser> users,
        RoleManager<StoreRole> roles,
        string email,
        string password)
    {
        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await users.IsInRoleAsync(existing, StoreRoles.Admin))
                throw new InvalidOperationException("The configured admin email belongs to a non-admin account.");

            return;
        }

        if (!await roles.RoleExistsAsync(StoreRoles.Admin))
            EnsureSucceeded(await roles.CreateAsync(new StoreRole { Name = StoreRoles.Admin }));

        var admin = new StoreUser { Email = email, UserName = email, EmailConfirmed = true };
        EnsureSucceeded(await users.CreateAsync(admin, password));
        EnsureSucceeded(await users.AddToRoleAsync(admin, StoreRoles.Admin));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"Identity seeding failed ({codes}).");
        }
    }
}
