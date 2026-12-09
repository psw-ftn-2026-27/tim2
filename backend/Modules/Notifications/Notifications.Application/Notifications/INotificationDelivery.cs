using Notifications.Application.NotificationInbox;

namespace Notifications.Application.Notifications;

public interface INotificationDelivery
{
    Task DeliverAsync(Guid recipientId, NotificationDto notification);
}
