using Microsoft.AspNetCore.SignalR;
using Notifications.Application.NotificationInbox;
using Notifications.Application.Notifications;

namespace Notifications.Api;

public sealed class SignalRNotificationDelivery : INotificationDelivery
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationDelivery(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task DeliverAsync(Guid recipientId, NotificationDto notification)
    {
        return _hubContext.Clients.User(recipientId.ToString()).SendAsync("NotificationReceived", notification);
    }
}
