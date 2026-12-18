using Notifications.Domain.Notifications;
using Shared.Tests;

namespace Notifications.Tests.Integration.Seeds;

internal static class NotificationSeed
{
    public static readonly Notification ExplorersOldReadGiftCard;
    public static readonly Notification ExplorersUnreadChallengeWithoutLink;
    public static readonly Notification ExplorersNewestUnreadGiftCard;
    public static readonly Notification SecondExplorersUnreadGiftCard;
    public static readonly Notification SecondExplorersReadChallenge;

    static NotificationSeed()
    {
        var now = DateTime.UtcNow;

        ExplorersOldReadGiftCard = new(WellKnownUsers.Explorer, NotificationType.GiftCard, "Gift card received", "You received a gift card worth 20 EC.", "/payment/gift-cards", now.AddDays(-3));
        ExplorersOldReadGiftCard.MarkAsRead(WellKnownUsers.Explorer);

        ExplorersUnreadChallengeWithoutLink = new(WellKnownUsers.Explorer, NotificationType.Challenge, "Challenge started", "A social challenge near you has started.", null, now.AddDays(-2));

        ExplorersNewestUnreadGiftCard = new(WellKnownUsers.Explorer, NotificationType.GiftCard, "Gift card received", "You received a gift card worth 50 EC.", "/payment/gift-cards", now.AddDays(-1));

        SecondExplorersUnreadGiftCard = new(WellKnownUsers.SecondExplorer, NotificationType.GiftCard, "Gift card received", "You received a gift card worth 30 EC.", "/payment/gift-cards", now.AddHours(-1));

        SecondExplorersReadChallenge = new(WellKnownUsers.SecondExplorer, NotificationType.Challenge, "Challenge finished", "A social challenge you joined has finished.", null, now.AddHours(-2));
        SecondExplorersReadChallenge.MarkAsRead(WellKnownUsers.SecondExplorer);
    }

    public static Notification[] All => [ExplorersOldReadGiftCard, ExplorersUnreadChallengeWithoutLink, ExplorersNewestUnreadGiftCard, SecondExplorersUnreadGiftCard, SecondExplorersReadChallenge];
}
