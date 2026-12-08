using System.Net;
using System.Net.Http.Json;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Payment.Application.DiscountBrowsing;
using Payment.Tests.Integration.Seeds;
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

        var tours = (await client.GetFromJsonAsync<List<DiscountedTourDto>>(Url, JsonOptions))!;

        tours.Select(tour => tour.TourId).Should().Contain([mountain.Id, TourSeed.PublishedMonasteries.Id]);
        tours.Select(tour => tour.TourId).Should().NotContain([TourSeed.PublishedVineyards.Id, TourSeed.PublishedBridgesWithTwoKeyPoints.Id]);
        tours.Should().BeInDescendingOrder(tour => tour.Percent);
        var discounted = tours.Single(tour => tour.TourId == mountain.Id);
        discounted.Should().Be(new DiscountedTourDto(mountain.Id, mountain.Name, mountain.Price, discount.Apply(mountain.Price), discount.Percent));
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_discounted_tours()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
