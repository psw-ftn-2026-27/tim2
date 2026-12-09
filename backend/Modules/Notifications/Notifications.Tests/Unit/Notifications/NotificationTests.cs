using FluentAssertions;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;
using Xunit;

namespace Notifications.Tests.Unit.Notifications;

public class NotificationTests
{
    private static readonly Guid Recipient = Guid.NewGuid();

    [Theory]
    [InlineData("")]
    [InlineData("payment/gift-cards")]
    [InlineData("https://example.com/payment/gift-cards")]
    public void Notification_with_a_link_that_does_not_start_with_a_slash_cannot_be_created(string link)
    {
        var create = () => new Notification(Recipient, NotificationType.GiftCard, "Gift card received", "You received a gift card.", link, DateTime.UtcNow);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void User_who_is_not_the_recipient_cannot_mark_the_notification_as_read()
    {
        var notification = CreateNotification();

        var markAsRead = () => notification.MarkAsRead(Guid.NewGuid());

        markAsRead.Should().Throw<NotFoundException>();
        notification.IsRead.Should().BeFalse();
    }

    [Fact]
    public void Marking_a_read_notification_as_read_again_leaves_it_read()
    {
        var notification = CreateNotification();
        notification.MarkAsRead(Recipient);

        var markAsReadAgain = () => notification.MarkAsRead(Recipient);

        markAsReadAgain.Should().NotThrow();
        notification.IsRead.Should().BeTrue();
    }

    private static Notification CreateNotification()
    {
        return new Notification(Recipient, NotificationType.GiftCard, "Gift card received", "You received a gift card.", "/payment/gift-cards", DateTime.UtcNow);
    }
}
