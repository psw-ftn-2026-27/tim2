using Notifications.Domain.Notifications;

namespace Notifications.Application.NotificationSettings;

public sealed record NotificationTypeSettingDto(NotificationType Type, bool IsTurnedOn);
