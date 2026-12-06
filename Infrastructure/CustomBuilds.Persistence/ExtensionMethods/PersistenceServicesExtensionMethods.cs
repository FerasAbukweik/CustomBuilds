using CustomBuilds.Application.Contracts.Caching;
using CustomBuilds.Application.Contracts.Images;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Infrastructure.ExtensionMethods;
using CustomBuilds.Infrastructure.Transactions;
using CustomBuilds.Persistence.Caching;
using CustomBuilds.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomBuilds.Persistence.ExtensionMethods;

internal static class PersistenceServicesExtensionMethods
{
    internal static IServiceCollection AddApplicationDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services.AddDbContext<ApplicationDbContext>(options => options.UseStoreDatabase(configuration))
            .AddScoped<ICacheGroupVersions, CacheGroupVersions>();
    }

    internal static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        return services.AddScoped<IImageRepository, ImageRepository>()
            .AddScoped<IAccessoryRepository, AccessoryRepository>()
            .AddScoped<ICartRepository, CartRepository>()
            .AddScoped<IOrderRepository, OrderRepository>()
            .AddScoped<INotificationRepository, NotificationRepository>()
            .AddScoped<IAccessoryCategoryRepository, AccessoryCategoryRepository>()
            .AddScoped<IControllerRepository, ControllerRepository>()
            .AddScoped<IControllerPartRepository, ControllerPartRepository>()
            .AddScoped<IRepository<PartOption>, PartOptionRepository>()
            .AddScoped<IControllerDesignRepository, ControllerDesignRepository>()
            .AddScoped<ISelectedDesignRepository, SelectedDesignRepository>()
            .AddScoped<IUnitOfWork<ApplicationDbContext>, EfUnitOfWork<ApplicationDbContext>>();
    }
}
