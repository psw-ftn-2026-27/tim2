using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationSettings;

public sealed class NotificationSettingsQueries
{
    private readonly IUserNotificationSettingsRepository _settingsRepository;

    public NotificationSettingsQueries(IUserNotificationSettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
    }

    public async Task<List<NotificationTypeSettingDto>> GetMineAsync(Guid userId)
    {
        var settings = await _settingsRepository.GetByUserIdAsync(userId);

        // A user without settings never turned anything off, so every type is on.
        return Enum.GetValues<NotificationType>()
            .Select(type => new NotificationTypeSettingDto(type, settings?.IsTurnedOn(type) ?? true))
            .ToList();
    }
}
