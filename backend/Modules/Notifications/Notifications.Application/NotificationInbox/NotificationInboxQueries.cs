using Notifications.Application.Notifications;
using Shared.Domain;

namespace Notifications.Application.NotificationInbox;

public sealed class NotificationInboxQueries
{
    private readonly INotificationReadRepository _notificationReadRepository;

    public NotificationInboxQueries(INotificationReadRepository notificationReadRepository)
    {
        _notificationReadRepository = notificationReadRepository;
    }

    public Task<PageResult<NotificationDto>> GetMineAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _notificationReadRepository.GetByRecipientAsync(userId, page, pageSize);
    }

    public async Task<UnreadNotificationCountDto> GetUnreadCountAsync(Guid userId)
    {
        var count = await _notificationReadRepository.CountUnreadByRecipientAsync(userId);
        return new UnreadNotificationCountDto(count);
    }
}
