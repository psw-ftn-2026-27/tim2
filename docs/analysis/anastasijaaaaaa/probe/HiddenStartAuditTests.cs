using System.Net.Http.Json;
using Exploration.Application.PreferredRegionManagement;
using Exploration.Domain.Locations;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Exploration.Tests.Integration.Audit;

// Passes while the problem exists: a user who neither bought nor wrote the tour computes its hidden start.
public class HiddenStartAuditTests : BaseIntegrationTest
{
    private const string Url = "/api/exploration/preferred-regions";
    private const double RadiusKm = 5;
    private readonly ITestOutputHelper _output;

    public HiddenStartAuditTests(ExplorationApiFactory factory, ITestOutputHelper output) : base(factory) => _output = output;

    [Fact]
    public async Task Stranger_computes_the_hidden_start_by_moving_their_region()
    {
        var tour = TourSeed.PublishedSkadarlijaWithOnlyHiddenKeyPointInBelgrade;
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        const double startLatitude = 44.80, startLongitude = 20.44;
        (await client.PostAsJsonAsync(Url, new PreferredRegionDataDto("r", startLatitude, startLongitude, RadiusKm))).EnsureSuccessStatusCode();
        var regionId = (await client.GetFromJsonAsync<List<PreferredRegionDto>>($"{Url}/mine", JsonOptions))!.Single().Id;
        var requests = 0;

        async Task<bool> Contains(double latitude, double longitude)
        {
            requests += 2;
            (await client.PutAsJsonAsync($"{Url}/{regionId}", new PreferredRegionDataDto("r", latitude, longitude, RadiusKm))).EnsureSuccessStatusCode();
            var page = await client.GetFromJsonAsync<PageResult<TourInRegionDto>>($"{Url}/{regionId}/tours?pageSize=100", JsonOptions);
            var item = page!.Items.SingleOrDefault(found => found.Id == tour.Id);
            item?.FirstKeyPointLatitude.Should().BeNull();
            return item is not null;
        }

        async Task<double> Edge(Func<double, Task<bool>> contains, double inside, double outside)
        {
            for (var step = 0; step < 16; step++)
            {
                var middle = (inside + outside) / 2;
                if (await contains(middle))
                {
                    inside = middle;
                }
                else
                {
                    outside = middle;
                }
            }
            return inside;
        }

        (await Contains(startLatitude, startLongitude)).Should().BeTrue();
        var north = await Edge(latitude => Contains(latitude, startLongitude), startLatitude, startLatitude + 0.2);
        var south = await Edge(latitude => Contains(latitude, startLongitude), startLatitude, startLatitude - 0.2);
        var foundLatitude = (north + south) / 2;
        var east = await Edge(longitude => Contains(foundLatitude, longitude), startLongitude, startLongitude + 0.2);
        var west = await Edge(longitude => Contains(foundLatitude, longitude), startLongitude, startLongitude - 0.2);
        var found = new Location(foundLatitude, (east + west) / 2);

        var error = found.DistanceInMetersTo(tour.KeyPoints[0].Location);
        _output.WriteLine($"found {found.Latitude}, {found.Longitude}; error {error:F2} m; requests {requests}");
        tour.KeyPoints[0].IsVisibleBeforePurchase.Should().BeFalse();
        error.Should().BeLessThan(10);
    }
}
