using CustomBuilds.Api.Hubs;
using CustomBuilds.Application.Features.Notifications.DTOs;
using Microsoft.AspNetCore.SignalR;

namespace CustomBuilds.Api.Services;

internal sealed class SignalRNotificationService(
    IHubContext<NotificationHub, IHub> hub,
    ILogger<SignalRNotificationService> logger)
{
    public async Task Send(Guid accountId, NotificationDto notification)
    {
        try
        {
            await hub.Clients.User(accountId.ToString("D")).NewNotification(notification);
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "Could not deliver saved notification {NotificationId} over SignalR.", notification.Id);
        }
    }
}
