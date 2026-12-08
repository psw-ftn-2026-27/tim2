using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Notifications.Domain.Notifications;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Payment.Application.GiftCardGifting;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration;

public sealed class NotificationsApiTests : BaseIntegrationTest
{
    public NotificationsApiTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Gifting_a_gift_card_leaves_the_recipient_an_unread_payment_notification()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new PurchaseGiftCardDto("second-explorer@test.com", 40, "Uzivaj");
        int notificationCount;
        using (var arrangeContext = Factory.CreateContext<NotificationsDbContext>())
        {
            notificationCount = arrangeContext.Notifications.Count(notification => notification.RecipientId == WellKnownUsers.SecondExplorer);
        }

        var response = await client.PostAsJsonAsync("/api/payment/gift-cards", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        var received = assertContext.Notifications.Where(notification => notification.RecipientId == WellKnownUsers.SecondExplorer).ToList();
        received.Should().HaveCount(notificationCount + 1);
        var sent = received.Should().ContainSingle(notification => NotificationSeed.All.All(seeded => seeded.Id != notification.Id)).Subject;
        sent.Type.Should().Be(NotificationType.Payment);
        sent.IsRead.Should().BeFalse();
    }
}
