using Notifications.Domain.Notifications;
using Notifications.Domain.NotificationSettings;

namespace Notifications.Application.NotificationSettings;

public sealed class NotificationSettingsService
{
    private readonly IUserNotificationSettingsRepository _settingsRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationSettingsService(IUserNotificationSettingsRepository settingsRepository, IUnitOfWork unitOfWork)
    {
        _settingsRepository = settingsRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task TurnOffAsync(NotificationType type, Guid userId)
    {
        var settings = await GetOrCreateSettingsAsync(userId);

        settings.TurnOff(type);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task TurnOnAsync(NotificationType type, Guid userId)
    {
        var settings = await GetOrCreateSettingsAsync(userId);

        settings.TurnOn(type);
        await _unitOfWork.SaveChangesAsync();
    }

    // A user's first change creates the settings, because until then every type is on.
    private async Task<UserNotificationSettings> GetOrCreateSettingsAsync(Guid userId)
    {
        var settings = await _settingsRepository.GetByUserIdAsync(userId);
        if (settings is null)
        {
            settings = new UserNotificationSettings(userId);
            _settingsRepository.Add(settings);
        }
        return settings;
    }
}
