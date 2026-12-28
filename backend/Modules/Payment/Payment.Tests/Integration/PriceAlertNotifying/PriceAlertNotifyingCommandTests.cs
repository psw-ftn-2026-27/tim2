using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.PriceAlertNotifying;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PriceAlertNotifying;

// This command has no endpoint, because the periodic job runs it, so the tests call the service.
public class PriceAlertNotifyingCommandTests : BaseIntegrationTest
{
    public PriceAlertNotifyingCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Alert_whose_price_was_reached_is_triggered_and_its_user_is_notified()
    {
        var alert = PriceAlertSeed.FifthExplorerReachedMountain;
        var price = DiscountSeed.SecondExplorerActiveMountain.Apply(TourSeed.PublishedExpensiveMountain.Price);
        var before = await NotificationsOfAsync(alert.UserId);

        await RunAsync();

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.PriceAlerts.Single(saved => saved.Id == alert.Id).TriggeredAt.Should().NotBeNull();
        var received = (await NotificationsOfAsync(alert.UserId))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = "PriceDrop",
            Text = $"{alert.ProductName} now costs {price} EC, below your price of {alert.TargetPrice} EC.",
            Link = $"/payment/cart/add/{alert.ProductEntityId}",
        });
    }

    [Fact]
    public async Task Alerts_whose_price_was_not_reached_or_whose_tour_is_no_longer_offered_stay_active()
    {
        await RunAsync();

        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var alerts = assertContext.PriceAlerts.Where(alert => alert.UserId == WellKnownUsers.ThirdExplorer).ToList();
        alerts.Should().NotBeEmpty().And.OnlyContain(alert => alert.TriggeredAt == null);
    }

    [Fact]
    public async Task User_is_notified_about_a_reached_alert_only_once()
    {
        await RunAsync();
        var before = await NotificationsOfAsync(WellKnownUsers.FifthExplorer);

        await RunAsync();

        (await NotificationsOfAsync(WellKnownUsers.FifthExplorer)).Should().HaveSameCount(before);
    }

    // The user loaded the alert before the job triggered it, and saves after it.
    [Fact]
    public async Task Change_of_an_alert_that_was_triggered_in_the_meantime_is_turned_away()
    {
        var alertId = PriceAlertSeed.FifthExplorerReachedMountain.Id;
        using var usersContext = Factory.CreateContext<PaymentDbContext>();
        var alert = usersContext.PriceAlerts.Single(alert => alert.Id == alertId);
        await RunAsync();
        alert.ChangeTargetPrice(2000, 2250);

        var save = () => usersContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var stored = assertContext.PriceAlerts.Single(alert => alert.Id == alertId);
        stored.TriggeredAt.Should().NotBeNull();
        stored.TargetPrice.Should().Be(PriceAlertSeed.FifthExplorerReachedMountain.TargetPrice);
    }

    private async Task RunAsync()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<PriceAlertNotifyingService>().NotifyAboutReachedAlertsAsync();
    }
}
