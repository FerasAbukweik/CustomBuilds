using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomBuilds.Infrastructure.ExtensionMethods;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services.AddInfrastructureOptions(configuration)
            .AddRedis(configuration)
            .AddServices();
    }
}
