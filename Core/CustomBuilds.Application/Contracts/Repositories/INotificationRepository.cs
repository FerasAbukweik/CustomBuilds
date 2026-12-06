using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Notifications.DTOs;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Repositories;

public interface INotificationRepository : IRepository<Notification>
{
    Task<LazyResponseDTO<NotificationDto>> List(
        Guid accountId,
        ILazyRequest page,
        CancellationToken ct = default);

    Task MarkAllRead(
        Guid accountId,
        CancellationToken ct = default);
}
