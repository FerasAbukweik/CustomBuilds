using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Notifications.DTOs;
using CustomBuilds.Domain.Entities;
using CustomBuilds.Infrastructure.ExtensionMethods;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Persistence.Repositories;

internal sealed class NotificationRepository(ApplicationDbContext db)
    : Repository<Notification>(db), INotificationRepository
{
    public Task<LazyResponseDTO<NotificationDto>> List(
        Guid accountId,
        ILazyRequest page,
        CancellationToken ct = default)
    {
        var notifications = Filter(notification => notification.AccountId == accountId);
        return notifications.OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .Select(notification => new NotificationDto(notification.Id, notification.OrderId,
                notification.Status, notification.CreatedAt, notification.IsRead))
            .ReadPageAsync(page, ct);
    }

    public async Task MarkAllRead(
        Guid accountId,
        CancellationToken ct = default)
    {
        await Context.Notifications
            .Where(notification => notification.AccountId == accountId && !notification.IsRead)
            .ExecuteUpdateAsync(update => update.SetProperty(notification => notification.IsRead, true), ct);
    }
}
