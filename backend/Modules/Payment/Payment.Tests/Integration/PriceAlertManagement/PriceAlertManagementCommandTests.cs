using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.PriceAlertManagement;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PriceAlertManagement;

public class PriceAlertManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/price-alerts";

    public PriceAlertManagementCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Setting_a_price_alert_saves_it_for_the_user()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedCheapGallery;

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(tour.Id, 400));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var alertId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var alert = assertContext.PriceAlerts.Single(alert => alert.Id == alertId);
        alert.UserId.Should().Be(WellKnownUsers.Explorer);
        alert.ProductEntityId.Should().Be(tour.Id);
        alert.ProductName.Should().Be(tour.Name);
        alert.TargetPrice.Should().Be(400);
    }

    // The target is below the regular price, but not below the price the tour has on its discount.
    [Fact]
    public async Task Setting_a_target_price_above_the_discounted_price_of_today_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var tour = TourSeed.PublishedExpensiveMountain;
        var targetPrice = DiscountSeed.SecondExplorerActiveMountain.Apply(tour.Price) + 1;
        var alertCount = CountAlerts();

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(tour.Id, targetPrice));

        targetPrice.Should().BeLessThan(tour.Price);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        CountAlerts().Should().Be(alertCount);
    }

    [Fact]
    public async Task Setting_an_alert_beyond_the_limit_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var alertCount = CountAlerts();

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(TourSeed.PublishedCheapGallery.Id, 400));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        CountAlerts().Should().Be(alertCount);
    }

    [Fact]
    public async Task Triggered_alert_leaves_room_for_another_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(TourSeed.PublishedCheapGallery.Id, 400));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Setting_an_alert_for_an_unpublished_tour_is_rejected_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var alertCount = CountAlerts();

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(TourSeed.DraftOldTownWithThreeKeyPoints.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        CountAlerts().Should().Be(alertCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_set_a_price_alert()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(TourSeed.PublishedCheapGallery.Id, 400));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_set_a_price_alert()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, new CreatePriceAlertDto(TourSeed.PublishedCheapGallery.Id, 400));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Changing_a_price_alert_saves_its_new_target_price()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var alertId = PriceAlertSeed.ThirdExplorerSkadarlija.Id;

        var response = await client.PutAsJsonAsync($"{Url}/{alertId}", new UpdatePriceAlertDto(250));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        TargetPriceOf(alertId).Should().Be(250);
    }

    [Fact]
    public async Task Changing_the_target_price_to_the_current_price_is_rejected_and_it_stays_as_it_was()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = PriceAlertSeed.ThirdExplorerSkadarlija;
        var currentPrice = TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Price;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", new UpdatePriceAlertDto(currentPrice));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        TargetPriceOf(seeded.Id).Should().Be(seeded.TargetPrice);
    }

    [Fact]
    public async Task Changing_another_users_price_alert_is_not_found_and_it_stays_as_it_was()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = PriceAlertSeed.ThirdExplorerSkadarlija;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", new UpdatePriceAlertDto(250));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        TargetPriceOf(seeded.Id).Should().Be(seeded.TargetPrice);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_price_alert()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"{Url}/{PriceAlertSeed.ThirdExplorerSkadarlija.Id}", new UpdatePriceAlertDto(250));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_price_alert()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"{Url}/{PriceAlertSeed.ThirdExplorerSkadarlija.Id}", new UpdatePriceAlertDto(250));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // An alert whose tour is no longer offered cannot be changed, but it can still be removed.
    [Fact]
    public async Task Deleting_a_price_alert_of_an_archived_tour_removes_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var alertId = PriceAlertSeed.ThirdExplorerArchivedCastle.Id;

        var response = await client.DeleteAsync($"{Url}/{alertId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.PriceAlerts.Any(alert => alert.Id == alertId).Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_another_users_price_alert_is_not_found_and_it_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var alertId = PriceAlertSeed.ThirdExplorerSkadarlija.Id;

        var response = await client.DeleteAsync($"{Url}/{alertId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.PriceAlerts.Any(alert => alert.Id == alertId).Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_price_alert()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"{Url}/{PriceAlertSeed.ThirdExplorerSkadarlija.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_price_alert()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"{Url}/{PriceAlertSeed.ThirdExplorerSkadarlija.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private int CountAlerts()
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        return context.PriceAlerts.Count();
    }

    private int TargetPriceOf(Guid alertId)
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        return context.PriceAlerts.Single(alert => alert.Id == alertId).TargetPrice;
    }
}
