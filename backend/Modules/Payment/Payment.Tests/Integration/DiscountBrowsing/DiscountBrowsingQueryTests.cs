using System.Net;
using System.Net.Http.Json;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.DiscountBrowsing;
using Payment.Application.Discounts;
using Payment.Domain.Discounts;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.DiscountBrowsing;

public class DiscountBrowsingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/payment/discounts/active";

    public DiscountBrowsingQueryTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Discounted_tours_list_the_tours_of_active_discounts_with_the_biggest_discount_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var mountain = TourSeed.PublishedExpensiveMountain;
        var discount = DiscountSeed.SecondExplorerActiveMountain;

        var page = (await client.GetFromJsonAsync<PageResult<DiscountedTourDto>>(Url, JsonOptions))!;

        page.Items.Select(tour => tour.TourId).Should().Contain([mountain.Id, TourSeed.PublishedMonasteries.Id]);
        page.Items.Select(tour => tour.TourId).Should().NotContain([TourSeed.PublishedVineyards.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Id]);
        page.Items.Should().BeInDescendingOrder(tour => tour.DiscountPercent);
        page.Items.Single(tour => tour.TourId == mountain.Id).Should()
            .Be(new DiscountedTourDto(mountain.Id, mountain.Name, mountain.Price, discount.Percent, discount.Apply(mountain.Price)));
    }

    [Fact]
    public async Task Discounted_tours_with_the_same_percent_are_listed_by_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var percent = DiscountSeed.SecondExplorerActiveSynagogue.Percent;

        var page = (await client.GetFromJsonAsync<PageResult<DiscountedTourDto>>(Url, JsonOptions))!;

        var samePercent = page.Items.Where(tour => tour.DiscountPercent == percent).ToList();
        samePercent.Should().HaveCountGreaterThan(1);
        samePercent.Should().BeInAscendingOrder(tour => tour.Name);
    }

    [Fact]
    public async Task Discounted_tours_can_be_listed_with_the_smallest_discount_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = (await client.GetFromJsonAsync<PageResult<DiscountedTourDto>>($"{Url}?biggestFirst=false", JsonOptions))!;

        page.Items.Should().HaveCountGreaterThan(1);
        page.Items.Should().BeInAscendingOrder(tour => tour.DiscountPercent);
    }

    [Fact]
    public async Task Discounted_tours_are_paged_over_the_published_tours_on_discount_today()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = (await client.GetFromJsonAsync<PageResult<DiscountedTourDto>>($"{Url}?page=1&pageSize=1", JsonOptions))!;

        page.Items.Should().HaveCount(1);
        page.TotalCount.Should().Be(PublishedToursOnDiscountToday());
    }

    [Fact]
    public async Task The_last_page_of_discounted_tours_is_full_although_an_unpublished_tour_is_on_discount()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var lastPage = PublishedToursOnDiscountToday();

        var page = (await client.GetFromJsonAsync<PageResult<DiscountedTourDto>>($"{Url}?page={lastPage}&pageSize=1", JsonOptions))!;

        page.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_tour_that_is_no_longer_published_is_not_listed_although_its_discount_is_active()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = (await client.GetFromJsonAsync<PageResult<DiscountedTourDto>>($"{Url}?pageSize=100", JsonOptions))!;

        page.Items.Select(tour => tour.TourId).Should().NotContain(TourSeed.ArchivedCastle.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_discounted_tours()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_discounted_tours()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static int PublishedToursOnDiscountToday()
    {
        var today = DiscountCalendar.Today();

        return DiscountSeed.All
            .Where(discount => discount.Status(today) == DiscountStatus.Active)
            .SelectMany(discount => discount.Products)
            .Count(product => TourSeed.All.Any(tour => tour.Id == product.ProductEntityId && tour.Status == TourStatus.Published));
    }
}
