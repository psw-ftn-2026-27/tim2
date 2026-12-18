using Notifications.Domain.Notifications;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Notifications.Domain.NotificationSettings;

public sealed class UserNotificationSettings : AggregateRoot
{
    private readonly List<NotificationType> _disabledTypes = [];

    public Guid UserId { get; private set; }
    public IReadOnlyList<NotificationType> DisabledTypes => _disabledTypes;

    private UserNotificationSettings() { }

    public UserNotificationSettings(Guid userId)
        : base(Guid.NewGuid())
    {
        UserId = userId;
    }

    public void TurnOff(NotificationType type)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException($"Notification type {type} does not exist.");
        }
        if (_disabledTypes.Contains(type))
        {
            return;
        }

        _disabledTypes.Add(type);
    }

    public void TurnOn(NotificationType type)
    {
        _disabledTypes.Remove(type);
    }

    public bool IsTurnedOn(NotificationType type)
    {
        return !_disabledTypes.Contains(type);
    }
}
