using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Exploration.Application.PreferredRegionManagement;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.PreferredRegionManagement;

public class PreferredRegionManagementQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/exploration/preferred-regions";

    public PreferredRegionManagementQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_gets_their_own_regions_and_not_someone_elses()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var regions = await client.GetFromJsonAsync<List<PreferredRegionDto>>($"{Url}/mine", JsonOptions);

        var expected = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions
            .Select(region => new PreferredRegionDto(region.Id, region.Name, region.Area.Center.Latitude, region.Area.Center.Longitude, region.Area.RadiusKm));
        regions.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Tourist_cannot_see_tours_in_someone_elses_region()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PreferredRegionsSeed.BuyersBelgrade.Regions[0].Id}/tours");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Region_shows_only_published_tours()
    {
        var region = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var tours = await client.GetFromJsonAsync<PageResult<TourInRegionDto>>($"{Url}/{region.Id}/tours?pageSize=100", JsonOptions);

        var expected = TourSeed.All.Where(tour => tour.Status == TourStatus.Published
            && region.Area.Center.DistanceInMetersTo(tour.KeyPoints[0].Location) <= region.Area.RadiusKm * 1000);
        tours!.Items.Select(tour => tour.Id).Should().BeEquivalentTo(expected.Select(tour => tour.Id));
        tours.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedKalemegdanWithVisibleKeyPointInBelgrade.Id);
        tours.TotalCount.Should().Be(tours.Items.Count);
    }

    [Fact]
    public async Task Region_shows_a_tour_that_starts_in_it_and_not_one_that_only_passes_through_it()
    {
        var region = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions[1];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var tours = await client.GetFromJsonAsync<PageResult<TourInRegionDto>>($"{Url}/{region.Id}/tours?pageSize=100", JsonOptions);

        tours!.Items.Should().Contain(tour => tour.Id == TourSeed.PublishedExpensiveMountain.Id);
        tours.Items.Should().NotContain(tour => tour.Id == TourSeed.PublishedMonasteries.Id);
    }

    [Fact]
    public async Task Buyer_gets_the_hidden_start_of_the_purchased_tour_and_not_of_another_one()
    {
        var region = PreferredRegionsSeed.BuyersBelgrade.Regions[0];
        var client = Factory.CreateClientFor(TourPurchaseSeed.Buyer, "explorer");

        var body = await client.GetStringAsync($"{Url}/{region.Id}/tours?pageSize=100");

        ShouldShowStart(body, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade);
        ShouldHideStart(body, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade);
    }

    [Fact]
    public async Task Author_gets_the_hidden_start_of_their_own_tour_and_not_of_another_one()
    {
        var region = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var body = await client.GetStringAsync($"{Url}/{region.Id}/tours?pageSize=100");

        ShouldShowStart(body, TourSeed.PublishedAvalaWithFirstVisibleKeyPointOutsideBelgrade);
        ShouldHideStart(body, TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade);
    }

    private static void ShouldShowStart(string body, Tour tour)
    {
        var start = tour.KeyPoints[0].Location;
        var shown = Read(body).Items.Single(item => item.Id == tour.Id);
        shown.FirstKeyPointLatitude.Should().Be(start.Latitude);
        shown.FirstKeyPointLongitude.Should().Be(start.Longitude);
    }

    // The latitude must be nowhere in the response, not even in a field this test does not know about.
    private static void ShouldHideStart(string body, Tour tour)
    {
        var hidden = Read(body).Items.Single(item => item.Id == tour.Id);
        hidden.FirstKeyPointLatitude.Should().BeNull();
        hidden.FirstKeyPointLongitude.Should().BeNull();
        body.Should().NotContain(tour.KeyPoints[0].Location.Latitude.ToString(CultureInfo.InvariantCulture));
    }

    private static PageResult<TourInRegionDto> Read(string body)
    {
        return JsonSerializer.Deserialize<PageResult<TourInRegionDto>>(body, JsonOptions)!;
    }
}
