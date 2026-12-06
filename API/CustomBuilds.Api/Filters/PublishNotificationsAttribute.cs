using CustomBuilds.Api.Services;
using CustomBuilds.Persistence;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CustomBuilds.Api.Filters;

[AttributeUsage(AttributeTargets.Method)]
public sealed class PublishNotificationsAttribute : Attribute, IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(
        ResultExecutingContext context,
        ResultExecutionDelegate next)
    {
        // Action filters have committed before result filters run.
        var services = context.HttpContext.RequestServices;
        var notifications = services.GetRequiredService<ApplicationDbContext>().Notifications.Local;
        var publisher = services.GetRequiredService<NotificationService>();

        foreach (var notification in notifications)
            await publisher.SendSaved(notification);

        await next();
    }
}
