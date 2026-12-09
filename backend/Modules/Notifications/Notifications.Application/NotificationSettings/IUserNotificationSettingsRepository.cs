using Notifications.Domain.NotificationSettings;

namespace Notifications.Application.NotificationSettings;

public interface IUserNotificationSettingsRepository
{
    Task<UserNotificationSettings?> GetByUserIdAsync(Guid userId);
    void Add(UserNotificationSettings settings);
}
