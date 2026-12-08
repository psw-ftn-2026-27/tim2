using Notifications.Application.NotificationInbox;
using Shared.Domain;

namespace Notifications.Application.Notifications;

public interface INotificationReadRepository
{
    Task<PageResult<NotificationDto>> GetByRecipientAsync(Guid recipientId, int page, int pageSize);
    Task<int> CountUnreadByRecipientAsync(Guid recipientId);
}
