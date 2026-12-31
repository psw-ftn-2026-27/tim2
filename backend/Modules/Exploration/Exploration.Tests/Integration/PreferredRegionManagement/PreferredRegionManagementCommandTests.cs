using System.Net;
using System.Net.Http.Json;
using Exploration.Application.PreferredRegionManagement;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.PreferredRegionManagement;

public class PreferredRegionManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/exploration/preferred-regions";

    private static readonly PreferredRegionDataDto Nis = new("Niš", 43.3209, 21.8958, 4.5);

    public PreferredRegionManagementCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_without_regions_adds_their_first_one()
    {
        var touristId = Guid.NewGuid();
        var client = Factory.CreateClientFor(touristId, "explorer");

        var response = await client.PostAsJsonAsync(Url, Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == touristId).Regions.Single();
        stored.Name.Should().Be(Nis.Name);
        stored.Area.Center.Latitude.Should().Be(Nis.Latitude);
        stored.Area.Center.Longitude.Should().Be(Nis.Longitude);
        stored.Area.RadiusKm.Should().Be(Nis.RadiusKm);
    }

    [Fact]
    public async Task Tourist_with_regions_adds_another_one_next_to_them()
    {
        var seeded = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsJsonAsync(Url, Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == WellKnownUsers.Explorer);
        stored.Regions.Select(region => region.Name)
            .Should().BeEquivalentTo([.. seeded.Regions.Select(region => region.Name), Nis.Name]);
    }

    [Fact]
    public async Task Tourist_cannot_add_a_region_that_overlaps_an_existing_one_and_nothing_is_stored()
    {
        var seeded = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new PreferredRegionDataDto("Vračar", 44.8000, 20.4700, 2);

        var response = await client.PostAsJsonAsync(Url, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == WellKnownUsers.Explorer);
        stored.Regions.Select(region => region.Id).Should().BeEquivalentTo(seeded.Regions.Select(region => region.Id));
    }

    [Fact]
    public async Task Anonymous_user_cannot_add_a_region()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_add_a_region()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_changes_their_region()
    {
        var seeded = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == WellKnownUsers.Explorer)
            .Regions.Single(region => region.Id == seeded.Id);
        stored.Name.Should().Be(Nis.Name);
        stored.Area.Center.Latitude.Should().Be(Nis.Latitude);
        stored.Area.Center.Longitude.Should().Be(Nis.Longitude);
        stored.Area.RadiusKm.Should().Be(Nis.RadiusKm);
    }

    [Fact]
    public async Task Tourist_cannot_change_a_region_that_overlaps_another_one_after_the_change()
    {
        var seeded = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new PreferredRegionDataDto("Irig", 45.1000, 19.8600, 5);

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == WellKnownUsers.Explorer)
            .Regions.Single(region => region.Id == seeded.Id);
        stored.Name.Should().Be(seeded.Name);
        stored.Area.Should().Be(seeded.Area);
    }

    [Fact]
    public async Task Tourist_cannot_change_someone_elses_region()
    {
        var othersRegion = PreferredRegionsSeed.BuyersBelgrade.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync($"{Url}/{othersRegion.Id}", Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == TourPurchaseSeed.Buyer).Regions.Single();
        stored.Name.Should().Be(othersRegion.Name);
        stored.Area.Should().Be(othersRegion.Area);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_region()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"{Url}/{PreferredRegionsSeed.BuyersBelgrade.Regions[0].Id}", Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_region()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"{Url}/{PreferredRegionsSeed.BuyersBelgrade.Regions[0].Id}", Nis, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_deletes_their_region_and_keeps_the_others()
    {
        var seeded = PreferredRegionsSeed.ExplorersBelgradeAndFruskaGora;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"{Url}/{seeded.Regions[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.PreferredRegions.Single(regions => regions.TouristId == WellKnownUsers.Explorer);
        stored.Regions.Select(region => region.Id).Should().Equal(seeded.Regions[1].Id);
    }

    [Fact]
    public async Task Tourist_cannot_delete_someone_elses_region()
    {
        var othersRegion = PreferredRegionsSeed.BuyersBelgrade.Regions[0];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"{Url}/{othersRegion.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.PreferredRegions.Single(regions => regions.TouristId == TourPurchaseSeed.Buyer)
            .Regions.Should().Contain(region => region.Id == othersRegion.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_region()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"{Url}/{PreferredRegionsSeed.BuyersBelgrade.Regions[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_region()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"{Url}/{PreferredRegionsSeed.BuyersBelgrade.Regions[0].Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
