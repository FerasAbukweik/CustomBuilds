using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Infrastructure.Services;
using CustomBuilds.Infrastructure.Caching;
using CustomBuilds.Infrastructure.Options;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace CustomBuilds.Infrastructure.ExtensionMethods;

internal static class InfrastructureServicesExtensionMethods
{
    internal static IServiceCollection AddInfrastructureOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<CloudinaryOptions>(configuration.GetSection(CloudinaryOptions.SectionName));
        return services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));
    }

    internal static IServiceCollection AddRedis(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        if (configuration.GetConnectionString("Redis") is not { Length: > 0 } redis)
        {
            throw new InvalidOperationException("Configure ConnectionStrings:Redis before starting the application.");
        }

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redis;
        });
        services.AddOptions<RedisCacheOptions>()
            .Configure<IOptions<RedisOptions>>((options, redisOptions) =>
                options.InstanceName = redisOptions.Value.InstanceName);

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(redis);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        return services;
    }

    internal static IServiceCollection AddServices(this IServiceCollection services)
    {
        return services.AddScoped<IRequestCache, RedisRequestCache>()
            .AddScoped<ICloudinaryService, CloudinaryService>();
    }
}
