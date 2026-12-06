using CustomBuilds.Api.DTOs.Pagination;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Api.Filters;
using CustomBuilds.Application.Contracts.Notifications;
using CustomBuilds.Application.Features.Notifications.Queries;
using CustomBuilds.Application.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomBuilds.Api.Controllers;

[ApiController, Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/notifications")]
public sealed class NotificationsController(IMediator mediator, INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] LazyRequestDTO page,
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } accountId)
            return Unauthorized();

        return Ok(await mediator.Send(new ListNotificationsQuery(accountId, page), ct));
    }

    [HttpPatch("read")]
    [Transactional]
    public async Task<IActionResult> MarkAllRead(
        CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } accountId)
            return Unauthorized();

        await notifications.MarkAllRead(accountId, ct);
        return NoContent();
    }
}
