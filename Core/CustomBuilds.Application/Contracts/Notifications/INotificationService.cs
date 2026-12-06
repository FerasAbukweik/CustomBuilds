using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Application.Contracts.Notifications;

public interface INotificationService
{
    void Add(Order order);

    Task MarkAllRead(
        Guid accountId,
        CancellationToken ct = default);
}
