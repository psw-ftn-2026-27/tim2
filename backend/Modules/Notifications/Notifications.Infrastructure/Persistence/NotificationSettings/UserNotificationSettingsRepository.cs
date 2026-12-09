using Microsoft.EntityFrameworkCore;
using Notifications.Application.NotificationSettings;
using Notifications.Domain.NotificationSettings;

namespace Notifications.Infrastructure.Persistence.NotificationSettings;

internal sealed class UserNotificationSettingsRepository : IUserNotificationSettingsRepository
{
    private readonly NotificationsDbContext _dbContext;

    public UserNotificationSettingsRepository(NotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserNotificationSettings?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.UserNotificationSettings.FirstOrDefaultAsync(settings => settings.UserId == userId);
    }

    public void Add(UserNotificationSettings settings)
    {
        _dbContext.UserNotificationSettings.Add(settings);
    }
}
