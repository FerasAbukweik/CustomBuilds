using CustomBuilds.Application.Contracts.Notifications;
using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Application.Exceptions;

namespace CustomBuilds.Application.Features.Orders.Commands.AdvanceOrder;

public sealed class AdvanceOrderCommandHandler(
    IOrderRepository orders,
    INotificationService notifications)
    : IRequestHandler<AdvanceOrderCommand, Guid>
{
    public async Task<Guid> Handle(
        AdvanceOrderCommand request,
        CancellationToken ct = default)
    {
        var order = await orders.Find(request.Id, ct) ?? throw new NotFoundException("Order not found.");
        if (order.Version != request.Version)
            throw new ConflictException("Reload the order before updating fulfillment.");

        order.Advance(request.Stage, request.Carrier, request.TrackingNumber);
        notifications.Add(order);
        return order.Version;
    }
}
