using Microsoft.EntityFrameworkCore;
using Notifications.Application.NotificationInbox;
using Notifications.Application.Notifications;
using Shared.Domain;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal sealed class NotificationReadRepository : INotificationReadRepository
{
    private readonly NotificationsDbContext _dbContext;

    public NotificationReadRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<NotificationDto>> GetByRecipientAsync(Guid recipientId, int page, int pageSize)
    {
        var mine = _dbContext.Notifications.Where(notification => notification.RecipientId == recipientId);

        var totalCount = await mine.CountAsync();
        var items = await mine
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenBy(notification => notification.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Type,
                notification.Title,
                notification.Text,
                notification.Link,
                notification.CreatedAt,
                notification.IsRead))
            .ToListAsync();

        return new PageResult<NotificationDto>(items, totalCount);
    }

    public Task<int> CountUnreadByRecipientAsync(Guid recipientId)
    {
        return _dbContext.Notifications
            .CountAsync(notification => notification.RecipientId == recipientId && !notification.IsRead);
    }
}
