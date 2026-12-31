using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Exploration.Application.RegionOfferOverview;
using Exploration.Domain.Regions;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.RegionOfferOverview;

public class RegionOfferOverviewQueryTests : BaseIntegrationTest
{
    public RegionOfferOverviewQueryTests(ExplorationApiFactory factory) : base(factory) { }

    private static string OfferUrl(PreferredRegion region)
    {
        return $"/api/exploration/preferred-regions/{region.Id}/offer";
    }

    [Fact]
    public async Task Tourist_gets_the_offer_of_their_region_from_the_published_tours_that_start_in_it()
    {
        var region = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var offer = await client.GetFromJsonAsync<RegionOfferDto>(OfferUrl(region), JsonOptions);

        var tours = TourSeed.All.Where(tour => tour.Status == TourStatus.Published
            && region.Area.Center.DistanceInMetersTo(tour.KeyPoints[0].Location) <= region.Area.RadiusKm * 1000).ToList();
        var walkingMinutes = tours.SelectMany(tour => tour.TransportTimes)
            .Where(time => time.Transport == TransportMode.Walking)
            .Average(time => time.Minutes);
        offer!.TourCount.Should().Be(tours.Count);
        offer.LowestPrice.Should().Be(tours.Min(tour => tour.Price));
        offer.HighestPrice.Should().Be(tours.Max(tour => tour.Price));
        offer.AverageLengthKm.Should().BeApproximately(tours.Average(tour => tour.LengthKm!.Value), 0.001);
        offer.RecentTourCount.Should().Be(tours.Count);
        offer.MissingCriteria.Should().BeEmpty();
        offer.MatchingTourCount.Should().NotBeNull();
        offer.AverageTimes.Should().Equal(new AverageTransportTimeDto(TransportMode.Walking, walkingMinutes));
    }

    [Fact]
    public async Task Tourist_does_not_get_the_offer_of_someone_elses_region()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(OfferUrl(PreferredRegionsSeed.BuyersBelgrade.Regions[0]));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // The nearest tour must be nowhere in the response, not even in a field this test does not know about.
    [Fact]
    public async Task Tourist_who_has_not_bought_the_nearest_tour_with_a_hidden_start_does_not_get_it_as_the_nearest()
    {
        var client = Factory.CreateClientFor(TourPurchaseSeed.Buyer, "explorer");

        var body = await client.GetStringAsync(OfferUrl(PreferredRegionsSeed.BuyersBelgrade.Regions[0]));

        var offer = JsonSerializer.Deserialize<RegionOfferDto>(body, JsonOptions)!;
        offer.NearestTour!.Id.Should().Be(TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade.Id);
        body.Should().NotContain(TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade.Id.ToString());
    }

    [Fact]
    public async Task Buyer_of_the_nearest_tour_with_a_hidden_start_gets_it_as_the_nearest()
    {
        var region = PreferredRegionsSeed.SixthExplorersBelgrade.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var offer = await client.GetFromJsonAsync<RegionOfferDto>(OfferUrl(region), JsonOptions);

        var nearest = TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade;
        offer!.NearestTour!.Id.Should().Be(nearest.Id);
        offer.NearestTour.DistanceKm.Should().BeApproximately(
            region.Area.Center.DistanceInMetersTo(nearest.KeyPoints[0].Location) / 1000, 0.001);
    }

    [Fact]
    public async Task Anonymous_user_cannot_get_the_offer_of_a_region()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(OfferUrl(PreferredRegionsSeed.BuyersBelgrade.Regions[0]));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_get_the_offer_of_a_region()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(OfferUrl(PreferredRegionsSeed.BuyersBelgrade.Regions[0]));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
