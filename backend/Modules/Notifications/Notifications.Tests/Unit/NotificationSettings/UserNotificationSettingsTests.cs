using FluentAssertions;
using Notifications.Domain.Notifications;
using Notifications.Domain.NotificationSettings;
using Shared.Domain.Exceptions;
using Xunit;

namespace Notifications.Tests.Unit.NotificationSettings;

public class UserNotificationSettingsTests
{
    [Fact]
    public void Turned_off_type_is_not_turned_on()
    {
        var settings = new UserNotificationSettings(Guid.NewGuid());

        settings.TurnOff(NotificationType.GiftCard);

        settings.IsTurnedOn(NotificationType.GiftCard).Should().BeFalse();
    }

    [Fact]
    public void Type_turned_on_again_is_turned_on()
    {
        var settings = new UserNotificationSettings(Guid.NewGuid());
        settings.TurnOff(NotificationType.GiftCard);

        settings.TurnOn(NotificationType.GiftCard);

        settings.IsTurnedOn(NotificationType.GiftCard).Should().BeTrue();
    }

    [Fact]
    public void Type_outside_the_platform_list_cannot_be_turned_off()
    {
        var settings = new UserNotificationSettings(Guid.NewGuid());

        var turnOff = () => settings.TurnOff((NotificationType)99);

        turnOff.Should().Throw<DomainException>();
        settings.DisabledTypes.Should().BeEmpty();
    }
}
