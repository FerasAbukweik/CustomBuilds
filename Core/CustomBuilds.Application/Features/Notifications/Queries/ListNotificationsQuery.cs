using CustomBuilds.Application.Contracts.Pagination;
using CustomBuilds.Application.DTOs;
using CustomBuilds.Application.Features.Notifications.DTOs;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Features.Notifications.Queries;

public sealed record ListNotificationsQuery(
    Guid AccountId,
    ILazyRequest Page) : IRequest<LazyResponseDTO<NotificationDto>>;
