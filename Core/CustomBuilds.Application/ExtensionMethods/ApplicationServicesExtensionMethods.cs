using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Services;
using System.Reflection;
using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Decorators;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Utilities.Caching;
using CustomBuilds.Application.Utilities.Transactions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CustomBuilds.Application.ExtensionMethods;

public static class ApplicationServicesExtensionMethods
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddLogging();
        services.AddScoped<IMediator, Mediator>();
        services.AddScoped(provider => new Lazy<IRequestCache>(provider.GetRequiredService<IRequestCache>));
        services.AddScoped(provider => new Lazy<ICacheGroupVersions>(provider.GetRequiredService<ICacheGroupVersions>));
        services.AddScoped<RequestCacheInvalidator>();
        services.AddScoped<StoreCommitCallbacks>();
        services.AddScoped<IImageService, ImageService>();
        return services;
    }

    public static IServiceCollection AddHandlers(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
            assemblies = [typeof(Mediator).Assembly];

        services.Scan(scan => scan.FromAssemblies(assemblies)
            .AddClasses(types => types.AssignableTo(typeof(IRequestHandler<,>))
                .Where(type => !type.IsGenericTypeDefinition), publicOnly: false)
            .AsImplementedInterfaces().WithScopedLifetime()
            .AddClasses(types => types.AssignableTo(typeof(IRequestHandler<>))
                .Where(type => !type.IsGenericTypeDefinition), publicOnly: false)
            .AsImplementedInterfaces().WithScopedLifetime());
        return services;
    }

    public static IServiceCollection AddValidators(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
            assemblies = [typeof(Mediator).Assembly];

        foreach (var assembly in assemblies)
            services.AddValidatorsFromAssembly(assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        return services;
    }

    public static IServiceCollection AddDecorators(this IServiceCollection services)
    {
        services.Decorate(typeof(IRequestHandler<,>), typeof(LoggingDecorator<,>));
        services.Decorate(typeof(IRequestHandler<>), typeof(LoggingDecorator<>));
        services.Decorate(typeof(IRequestHandler<,>), typeof(CachingDecorator<,>));
        services.Decorate(typeof(IRequestHandler<>), typeof(CachingDecorator<>));
        return services;
    }
}
