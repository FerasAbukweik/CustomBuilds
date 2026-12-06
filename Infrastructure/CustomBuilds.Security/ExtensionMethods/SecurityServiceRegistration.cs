using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Infrastructure.Transactions;
using CustomBuilds.Security.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomBuilds.Security.ExtensionMethods;

public static class SecurityServiceRegistration
{
    public static IServiceCollection AddSecurityServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));

        return services.AddScoped<IUnitOfWork<ApplicationSecurityDbContext>, EfUnitOfWork<ApplicationSecurityDbContext>>()
            .AddSecurityDatabase(configuration)
            .AddAccountIdentity(configuration)
            .AddAccountServices()
            .AddTokenAuthentication(configuration);
    }
}
