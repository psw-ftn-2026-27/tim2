using Microsoft.Extensions.DependencyInjection;
using Notifications.Application.Notifications;

namespace Notifications.Api;

public static class NotificationsApiExtensions
{
    public static IMvcBuilder AddNotificationsControllers(this IMvcBuilder mvc)
    {
        // Live delivery is registered here, because its SignalR implementation lives in Api, which Infrastructure cannot see.
        mvc.Services.AddScoped<INotificationDelivery, SignalRNotificationDelivery>();

        return mvc.AddApplicationPart(typeof(NotificationsApiExtensions).Assembly);
    }
}
