using Notifications.Domain.Notifications;
using Notifications.Domain.NotificationSettings;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

internal static class UserNotificationSettingsSeed
{
    public static readonly UserNotificationSettings ThirdExplorersWithGiftCardTurnedOff;

    static UserNotificationSettingsSeed()
    {
        ThirdExplorersWithGiftCardTurnedOff = new(WellKnownUsers.ThirdExplorer);
        ThirdExplorersWithGiftCardTurnedOff.TurnOff(NotificationType.GiftCard);
    }

    public static UserNotificationSettings[] All => [ThirdExplorersWithGiftCardTurnedOff];
}
