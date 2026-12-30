using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chat.Api;

// The connection of an open chat page. It has no methods, because only the server sends; messages are sent over HTTP.
[Authorize]
public sealed class ChatHub : Hub
{
}
