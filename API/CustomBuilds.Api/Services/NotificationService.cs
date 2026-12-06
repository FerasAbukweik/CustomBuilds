using CustomBuilds.Application.Contracts.Notifications;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Features.Notifications.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Api.Services;

internal sealed class NotificationService(
    INotificationRepository notifications,
    SignalRNotificationService signalR) : INotificationService
{
    public void Add(Order order)
    {
        notifications.Add(new Notification(order));
    }

    public Task MarkAllRead(
        Guid accountId,
        CancellationToken ct = default)
    {
        return notifications.MarkAllRead(accountId, ct);
    }

    public Task SendSaved(Notification notification)
    {
        return signalR.Send(notification.AccountId, notification.ToDto());
    }
}
