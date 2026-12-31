using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Notifications.Domain.Notifications;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Payment.Application.GiftCardGifting;
using Shared.Tests;
using Xunit;
using ContractNotificationType = Notifications.Contracts.NotificationType;
using NotificationType = Notifications.Domain.Notifications.NotificationType;

namespace Notifications.Tests.Integration;

public sealed class NotificationsApiTests : BaseIntegrationTest
{
    // The wealthy buyer from WalletSeed in Payment.Tests; the seed is internal there, so its id is repeated here.
    private static readonly Guid WealthyBuyer = Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    public NotificationsApiTests(NotificationsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Gifting_a_gift_card_leaves_the_recipient_an_unread_gift_card_notification()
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
        sent.Type.Should().Be(NotificationType.GiftCard);
        sent.IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task Gifting_a_gift_card_to_a_recipient_who_turned_off_gift_cards_gifts_the_card_and_leaves_no_notification()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new PurchaseGiftCardDto("third-explorer@test.com", 20, "Srecno");
        int notificationCount;
        using (var arrangeContext = Factory.CreateContext<NotificationsDbContext>())
        {
            notificationCount = arrangeContext.Notifications.Count(notification => notification.RecipientId == WellKnownUsers.ThirdExplorer);
        }

        var response = await client.PostAsJsonAsync("/api/payment/gift-cards", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<Guid>()).Should().NotBeEmpty();
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications.Count(notification => notification.RecipientId == WellKnownUsers.ThirdExplorer)
            .Should().Be(notificationCount);
        Factory.Delivery.Deliveries.Should().NotContain(delivered => delivered.RecipientId == WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task Sending_a_notification_stores_it_and_hands_it_to_delivery_only_for_its_recipient()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var dto = new PurchaseGiftCardDto("second-explorer@test.com", 25, "Srecno");

        var response = await client.PostAsJsonAsync("/api/payment/gift-cards", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        var stored = assertContext.Notifications
            .Where(notification => notification.RecipientId == WellKnownUsers.SecondExplorer)
            .ToList()
            .Should().ContainSingle(notification => NotificationSeed.All.All(seeded => seeded.Id != notification.Id)).Subject;
        var delivery = Factory.Delivery.Deliveries.Should().ContainSingle(delivered => delivered.Notification.Id == stored.Id).Subject;
        delivery.RecipientId.Should().Be(WellKnownUsers.SecondExplorer);
    }

    [Theory]
    [InlineData(ContractNotificationType.GiftCard, NotificationType.GiftCard)]
    [InlineData(ContractNotificationType.WalletDeposit, NotificationType.WalletDeposit)]
    [InlineData(ContractNotificationType.TourPurchase, NotificationType.TourPurchase)]
    [InlineData(ContractNotificationType.Challenge, NotificationType.Challenge)]
    [InlineData(ContractNotificationType.PriceDrop, NotificationType.PriceDrop)]
    [InlineData(ContractNotificationType.TourPublished, NotificationType.TourPublished)]
    [InlineData(ContractNotificationType.TourReview, NotificationType.TourReview)]
    [InlineData(ContractNotificationType.SurveyRecommendation, NotificationType.SurveyRecommendation)]
    [InlineData(ContractNotificationType.Budget, NotificationType.Budget)]
    public async Task Notification_sent_by_another_module_is_stored_with_the_type_it_was_sent_with(ContractNotificationType sentType, NotificationType expectedType)
    {
        using var scope = Factory.Services.CreateScope();
        var notificationsApi = scope.ServiceProvider.GetRequiredService<INotificationsApi>();

        await notificationsApi.SendAsync(WellKnownUsers.SecondExplorer, sentType, "Title", "Text", "/payment/cart");

        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        var stored = assertContext.Notifications
            .Where(notification => notification.RecipientId == WellKnownUsers.SecondExplorer)
            .ToList()
            .Should().ContainSingle(notification => NotificationSeed.All.All(seeded => seeded.Id != notification.Id)).Subject;
        stored.Type.Should().Be(expectedType);
        stored.Link.Should().Be("/payment/cart");
    }

    [Fact]
    public async Task Gifting_a_gift_card_succeeds_even_when_delivering_the_notification_fails()
    {
        var client = Factory.CreateClientFor(WealthyBuyer, "explorer");
        var dto = new PurchaseGiftCardDto("explorer@test.com", 30, "Srecno");

        var response = await client.PostAsJsonAsync("/api/payment/gift-cards", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<NotificationsDbContext>();
        assertContext.Notifications
            .Where(notification => notification.RecipientId == FakeNotificationDelivery.FailingRecipient)
            .ToList()
            .Should().ContainSingle(notification => NotificationSeed.All.All(seeded => seeded.Id != notification.Id));
    }
}
