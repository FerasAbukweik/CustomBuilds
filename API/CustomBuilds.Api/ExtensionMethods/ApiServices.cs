using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Contracts.Notifications;
using CustomBuilds.Api.Services;

namespace CustomBuilds.Api.ExtensionMethods;

public static class ApiServices
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddSignalR();

        return services
            .AddHttpContextAccessor()
            .AddScoped<ICookieService, CookieService>()
            .AddScoped<SignalRNotificationService>()
            .AddScoped<NotificationService>()
            .AddScoped<INotificationService>(services => services.GetRequiredService<NotificationService>())
            .AddHttpApi()
            .AddAccountRateLimiter();
    }
}
