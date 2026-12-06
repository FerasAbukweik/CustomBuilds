using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Notifications.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Notifications.Queries;

public sealed class ListNotificationsQueryHandler(INotificationRepository notifications)
    : IRequestHandler<ListNotificationsQuery, LazyResponseDTO<NotificationDto>>
{
    public Task<LazyResponseDTO<NotificationDto>> Handle(
        ListNotificationsQuery request,
        CancellationToken ct = default)
    {
        return notifications.List(request.AccountId, request.Page, ct);
    }
}
