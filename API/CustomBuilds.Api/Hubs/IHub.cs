using CustomBuilds.Application.Features.Notifications.DTOs;

namespace CustomBuilds.Api.Hubs;

public interface IHub
{
    Task NewNotification(NotificationDto notification);
}
