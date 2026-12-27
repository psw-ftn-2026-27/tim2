using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.Discounts;
using Payment.Application.PriceHistoryViewing;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PriceHistoryViewing;

public class PriceHistoryViewingQueryTests : BaseIntegrationTest
{
    public PriceHistoryViewingQueryTests(PaymentApiFactory factory) : base(factory) { }

    // The seeded tour was published today, so its history holds a single, discounted day.
    [Fact]
    public async Task User_sees_the_price_since_the_tour_was_published_its_discount_and_their_target()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var alert = PriceAlertSeed.ThirdExplorerMountainOnDiscount;
        var discount = DiscountSeed.SecondExplorerActiveMountain;
        var today = DiscountCalendar.Today();

        var history = await client.GetFromJsonAsync<PriceHistoryDto>(UrlOf(alert.Id), JsonOptions);

        history!.TargetPrice.Should().Be(alert.TargetPrice);
        history.Days.Should().Equal(new DailyPriceDto(today, discount.Apply(TourSeed.PublishedExpensiveMountain.Price)));
        history.DiscountedPeriods.Should().Equal(new DiscountedDaysDto(today, today, discount.Percent));
    }

    [Fact]
    public async Task Price_history_of_another_users_alert_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(UrlOf(PriceAlertSeed.ThirdExplorerMountainOnDiscount.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Price_history_of_a_tour_no_longer_offered_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync(UrlOf(PriceAlertSeed.ThirdExplorerArchivedCastle.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_price_history()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(UrlOf(PriceAlertSeed.ThirdExplorerMountainOnDiscount.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_a_price_history()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(UrlOf(PriceAlertSeed.ThirdExplorerMountainOnDiscount.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string UrlOf(Guid alertId)
    {
        return $"/api/payment/price-alerts/{alertId}/price-history";
    }
}
