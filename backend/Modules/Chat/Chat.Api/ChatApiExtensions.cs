using Chat.Application.ChatRooms;
using Microsoft.Extensions.DependencyInjection;

namespace Chat.Api;

public static class ChatApiExtensions
{
    public static IMvcBuilder AddChatControllers(this IMvcBuilder mvc)
    {
        // Live delivery is registered here, because its SignalR implementation lives in Api, which Infrastructure cannot see.
        mvc.Services.AddScoped<IChatDelivery, SignalRChatDelivery>();

        return mvc.AddApplicationPart(typeof(ChatApiExtensions).Assembly);
    }
}
