using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Notifications.Api;

// The connection for live notifications. It has no methods, because only the server sends.
[Authorize]
public sealed class NotificationHub : Hub
{
}
