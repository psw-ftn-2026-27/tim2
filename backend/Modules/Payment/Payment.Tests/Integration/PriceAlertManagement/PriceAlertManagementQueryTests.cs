using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.PriceAlertManagement;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PriceAlertManagement;

public class PriceAlertManagementQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/price-alerts";

    public PriceAlertManagementQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_sees_only_their_own_alerts_closest_to_the_target_first_and_those_no_longer_offered_last()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var alerts = await client.GetFromJsonAsync<PageResult<PriceAlertDto>>(Url, JsonOptions);

        alerts!.Items.Select(alert => alert.Id).Should().Equal(
            PriceAlertSeed.ThirdExplorerMountainOnDiscount.Id,
            PriceAlertSeed.ThirdExplorerSkadarlija.Id,
            PriceAlertSeed.ThirdExplorerArchivedCastle.Id);
    }

    [Fact]
    public async Task Alert_shows_the_price_after_the_discount_of_today_and_how_far_it_is_above_the_target()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = PriceAlertSeed.ThirdExplorerMountainOnDiscount;
        var tour = TourSeed.PublishedExpensiveMountain;
        var priceToday = DiscountSeed.SecondExplorerActiveMountain.Apply(tour.Price);

        var alerts = await client.GetFromJsonAsync<PageResult<PriceAlertDto>>(Url, JsonOptions);

        alerts!.Items.Single(alert => alert.Id == seeded.Id).Should().Be(
            new PriceAlertDto(seeded.Id, tour.Id, tour.Name, seeded.TargetPrice, priceToday, priceToday - seeded.TargetPrice, null));
    }

    [Fact]
    public async Task Alert_of_a_tour_no_longer_offered_keeps_its_name_but_has_no_current_price()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = PriceAlertSeed.ThirdExplorerArchivedCastle;

        var alerts = await client.GetFromJsonAsync<PageResult<PriceAlertDto>>(Url, JsonOptions);

        alerts!.Items.Single(alert => alert.Id == seeded.Id).Should().Be(
            new PriceAlertDto(seeded.Id, seeded.ProductEntityId, seeded.ProductName, seeded.TargetPrice, null, null, null));
    }

    [Fact]
    public async Task Triggered_alert_is_listed_after_the_active_ones_with_the_time_it_was_triggered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

        var alerts = await client.GetFromJsonAsync<PageResult<PriceAlertDto>>(Url, JsonOptions);

        alerts!.Items.Select(alert => alert.Id).Should().Equal(
            PriceAlertSeed.FifthExplorerReachedMountain.Id,
            PriceAlertSeed.FifthExplorerTriggeredGallery.Id);
        alerts.Items[0].TriggeredAt.Should().BeNull();
        alerts.Items[1].TriggeredAt.Should().NotBeNull();
    }

    // Nine active alerts and a triggered one, which comes last, all for the same tour.
    [Fact]
    public async Task Second_page_continues_where_the_first_one_ends_and_the_total_counts_all_alerts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var firstPage = await client.GetFromJsonAsync<PageResult<PriceAlertDto>>($"{Url}?page=1&pageSize=6", JsonOptions);
        var secondPage = await client.GetFromJsonAsync<PageResult<PriceAlertDto>>($"{Url}?page=2&pageSize=6", JsonOptions);

        firstPage!.TotalCount.Should().Be(10);
        firstPage.Items.Select(alert => alert.TargetPrice).Should().Equal(9, 8, 7, 6, 5, 4);
        secondPage!.TotalCount.Should().Be(10);
        secondPage.Items.Select(alert => alert.TargetPrice).Should().Equal(3, 2, 1, 450);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_price_alerts()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_price_alerts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
