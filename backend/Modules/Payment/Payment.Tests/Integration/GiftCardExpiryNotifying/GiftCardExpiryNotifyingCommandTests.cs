using System.Globalization;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.GiftCardExpiryNotifying;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.GiftCardExpiryNotifying;

// This command has no endpoint, because the periodic job runs it, so the tests call the service.
public class GiftCardExpiryNotifyingCommandTests : BaseIntegrationTest
{
    public GiftCardExpiryNotifyingCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Recipient_of_a_gift_card_that_expires_soon_is_notified()
    {
        var giftCard = GiftCardSeed.SecondExplorerToFifthExplorerExpiringSoon;
        var before = await NotificationsOfAsync(giftCard.RecipientId);

        await RunAsync();

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.GiftCards.Single(saved => saved.Id == giftCard.Id).ExpiryNoticeSentAt.Should().NotBeNull();
        var received = (await NotificationsOfAsync(giftCard.RecipientId))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = "GiftCard",
            Text = $"Your gift card worth {giftCard.Amount} EC expires on {giftCard.ExpiresAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.",
            Link = "/payment/gift-cards",
        });
    }

    // The explorer holds a card valid for three more years, an expired one and two used ones, one of
    // which would expire soon.
    [Fact]
    public async Task Recipient_of_cards_that_are_used_expired_or_valid_for_long_is_not_notified()
    {
        var before = await NotificationsOfAsync(WellKnownUsers.Explorer);

        await RunAsync();

        (await NotificationsOfAsync(WellKnownUsers.Explorer)).Should().HaveSameCount(before);
    }

    [Fact]
    public async Task Recipient_is_notified_about_a_card_only_once()
    {
        await RunAsync();
        var before = await NotificationsOfAsync(WellKnownUsers.FifthExplorer);

        await RunAsync();

        (await NotificationsOfAsync(WellKnownUsers.FifthExplorer)).Should().HaveSameCount(before);
    }

    private async Task RunAsync()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<GiftCardExpiryNotifyingService>().NotifyAboutExpiringCardsAsync();
    }
}
