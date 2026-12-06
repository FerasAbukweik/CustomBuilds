using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Features.Notifications.DTOs;

public sealed record NotificationDto(
    Guid Id,
    Guid OrderId,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    bool IsRead);

public static class NotificationDtoMappingExtensions
{
    public static NotificationDto ToDto(this Notification notification)
    {
        return new(notification.Id, notification.OrderId, notification.Status, notification.CreatedAt, notification.IsRead);
    }
}
