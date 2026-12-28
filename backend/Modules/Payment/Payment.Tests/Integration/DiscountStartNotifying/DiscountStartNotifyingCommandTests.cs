using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.DiscountStartNotifying;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.DiscountStartNotifying;

// This command has no endpoint, because the periodic job runs it, so the tests call the service.
public class DiscountStartNotifyingCommandTests : BaseIntegrationTest
{
    public DiscountStartNotifyingCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Buyer_with_a_tour_in_the_cart_is_notified_when_its_discount_starts()
    {
        var discount = DiscountSeed.SecondExplorerActiveSynagogue;
        var before = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        await RunAsync();

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Discounts.Single(saved => saved.Id == discount.Id).StartNoticeSentAt.Should().NotBeNull();
        var received = (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = "PriceDrop",
            Text = $"{TourSeed.PublishedSynagogueWithSecretOnVisibleKeyPoint.Name} is now {discount.Percent}% off.",
            Link = "/payment/cart",
        });
    }

    [Fact]
    public async Task Buyers_are_not_notified_about_a_discount_that_starts_later_or_a_tour_no_longer_offered()
    {
        var scheduledBefore = await NotificationsOfAsync(WellKnownUsers.SecondExplorer);
        var archivedBefore = await NotificationsOfAsync(WalletSeed.BuyerOfArchivedTour);

        await RunAsync();

        (await NotificationsOfAsync(WellKnownUsers.SecondExplorer)).Should().HaveSameCount(scheduledBefore);
        (await NotificationsOfAsync(WalletSeed.BuyerOfArchivedTour)).Should().HaveSameCount(archivedBefore);
    }

    [Fact]
    public async Task Buyer_is_notified_about_a_started_discount_only_once()
    {
        await RunAsync();
        var before = await NotificationsOfAsync(WellKnownUsers.ThirdExplorer);

        await RunAsync();

        (await NotificationsOfAsync(WellKnownUsers.ThirdExplorer)).Should().HaveSameCount(before);
    }

    private async Task RunAsync()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DiscountStartNotifyingService>().NotifyAboutStartedDiscountsAsync();
    }
}
