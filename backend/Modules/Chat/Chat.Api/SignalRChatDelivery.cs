using Chat.Application.ChatRooms;
using Microsoft.AspNetCore.SignalR;

namespace Chat.Api;

public sealed class SignalRChatDelivery : IChatDelivery
{
    private readonly IHubContext<ChatHub> _hubContext;

    public SignalRChatDelivery(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task ChatChangedAsync(IReadOnlyList<Guid> userIds, ChatChangedDto chat)
    {
        var users = userIds.Select(userId => userId.ToString()).ToList();
        return _hubContext.Clients.Users(users).SendAsync("ChatChanged", chat);
    }
}
