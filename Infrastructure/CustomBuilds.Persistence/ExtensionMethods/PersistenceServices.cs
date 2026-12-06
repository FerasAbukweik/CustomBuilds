using CustomBuilds.Persistence.Import;
using CustomBuilds.Persistence.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomBuilds.Persistence.ExtensionMethods;

public static class PersistenceServices
{
    public static IServiceCollection AddPersistenceServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services
            .AddApplicationDatabase(configuration)
            .AddRepositories()
            .AddScoped<CatalogImageImport>()
            .AddHostedService<UnusedImageCleanupService>();
    }
}
