using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CustomBuilds.Api.Hubs;

[Authorize]
public sealed class NotificationHub : Hub<IHub>
{
}
