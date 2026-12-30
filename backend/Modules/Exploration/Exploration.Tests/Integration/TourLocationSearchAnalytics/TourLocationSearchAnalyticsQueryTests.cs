using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;
using Exploration.Domain.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourLocationSearchAnalytics;

public class TourLocationSearchAnalyticsQueryTests : BaseIntegrationTest
{
    private const string AnalyticsUrl = "/api/exploration/tour-location-searches/analytics";
    private const string ZonesUrl = "/api/exploration/tour-location-searches/zones";

    public TourLocationSearchAnalyticsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    // Seeded tours are published when the seeds are built, so the coverage tests ask for a period around today.
    private static string PeriodAroundToday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return $"from={today.AddDays(-7):O}&to={today.AddDays(7):O}";
    }

    // The database keeps a time to the microsecond.
    private static DateTime ToDatabasePrecision(DateTime time)
    {
        return new DateTime(time.Ticks - time.Ticks % 10, DateTimeKind.Utc);
    }

    [Fact]
    public async Task Area_summary_counts_searches_centered_in_the_area_during_the_period_including_its_borders_and_averages_searches_without_results_too()
    {
        TourLocationSearchRecord[] included =
        [
            TourLocationSearchRecordSeed.KragujevacSearchAtTheStartOfMarchSecondWithFourResults,
            TourLocationSearchRecordSeed.KragujevacSearchAtTheEndOfMarchFifteenthWithNoResults,
            TourLocationSearchRecordSeed.KragujevacSearchOnMarchNinthWithTwoResults
        ];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var analytics = await client.GetFromJsonAsync<LocationSearchAnalyticsDto>(
            $"{AnalyticsUrl}?latitude=44.0128&longitude=20.9114&radiusKm=5&from=2026-03-02&to=2026-03-15", JsonOptions);

        analytics!.SearchCount.Should().Be(included.Length);
        analytics.AverageResultCount.Should().Be(included.Average(search => search.ResultCount));
    }

    [Fact]
    public async Task Most_common_filters_count_only_the_searches_that_set_them()
    {
        TourLocationSearchRecord[] searches =
        [
            TourLocationSearchRecordSeed.CacakEasyModerateNatureWineSearchUpTo2000,
            TourLocationSearchRecordSeed.CacakModerateNatureHistorySearchUpTo2000,
            TourLocationSearchRecordSeed.CacakHardCapitalisedNatureMonasterySearchUpTo1500,
            TourLocationSearchRecordSeed.CacakSearchWithoutFilters,
            TourLocationSearchRecordSeed.SecondCacakSearchWithoutFilters,
            TourLocationSearchRecordSeed.CacakEasyHistoryMonasterySearchFrom500,
            TourLocationSearchRecordSeed.CacakModerateEasyWineSearchFrom500,
            TourLocationSearchRecordSeed.CacakHardSearchUpTo3000
        ];
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var analytics = await client.GetFromJsonAsync<LocationSearchAnalyticsDto>(
            $"{AnalyticsUrl}?latitude=43.8914&longitude=20.3497&radiusKm=5&from=2026-04-01&to=2026-04-30", JsonOptions);

        analytics!.MostCommonDifficulties.Should().Equal(
            new[] { TourDifficulty.Easy, TourDifficulty.Moderate, TourDifficulty.Hard }
                .Select(difficulty => new DifficultyCountDto(difficulty, searches.Count(search => search.Difficulties.Contains(difficulty)))));
        analytics.MostCommonTags.Should().Equal(
            new[] { "istorija", "manastir", "priroda" }
                .Select(tag => new TagCountDto(tag, searches.Count(search => search.Tags.Contains(tag)))));
        analytics.MostCommonPriceRanges.Should().Equal(
            new (int? Min, int? Max)[] { (0, 2000), (500, null), (null, 1500) }
                .Select(range => new PriceRangeCountDto(range.Min, range.Max,
                    searches.Count(search => search.MinPrice == range.Min && search.MaxPrice == range.Max))));
    }

    [Fact]
    public async Task Zone_with_ten_searches_averaging_fewer_than_three_results_is_highlighted_but_zones_with_nine_searches_or_an_average_of_exactly_three_are_not()
    {
        TourLocationSearchRecord[] centre =
        [
            TourLocationSearchRecordSeed.FirstOfTenNisCentreSearchesWithNoResults,
            TourLocationSearchRecordSeed.SecondOfTenNisCentreSearchesWithNoResults,
            TourLocationSearchRecordSeed.ThirdOfTenNisCentreSearchesWithOneResult,
            TourLocationSearchRecordSeed.FourthOfTenNisCentreSearchesWithTwoResults,
            TourLocationSearchRecordSeed.FifthOfTenNisCentreSearchesWithTwoResults,
            TourLocationSearchRecordSeed.SixthOfTenNisCentreSearchesWithThreeResults,
            TourLocationSearchRecordSeed.SeventhOfTenNisCentreSearchesWithFourResults,
            TourLocationSearchRecordSeed.EighthOfTenNisCentreSearchesWithFiveResults,
            TourLocationSearchRecordSeed.NinthOfTenNisCentreSearchesWithSixResults,
            TourLocationSearchRecordSeed.TenthOfTenNisCentreSearchesWithFiveResults
        ];
        var zone = new SearchZone(centre[0].Area.Center);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var analytics = await client.GetFromJsonAsync<LocationSearchAnalyticsDto>(
            $"{AnalyticsUrl}?latitude=43.3209&longitude=21.8958&radiusKm=5&from=2026-05-04&to=2026-05-10", JsonOptions);

        analytics!.Zones.Should().Equal(new SearchZoneDto(zone.Row, zone.Column, zone.SouthLatitude,
            zone.NorthLatitude, zone.WestLongitude, zone.EastLongitude, centre.Length, centre.Average(search => search.ResultCount),
            true, false));
    }

    [Fact]
    public async Task Zone_details_count_searches_for_every_week_of_the_period_in_order_including_weeks_without_searches()
    {
        TourLocationSearchRecord[] included =
        [
            TourLocationSearchRecordSeed.SuboticaSearchAtTheStartOfJuneThird,
            TourLocationSearchRecordSeed.SuboticaSearchOnJuneFifth,
            TourLocationSearchRecordSeed.SuboticaSearchOnJuneSeventeenth,
            TourLocationSearchRecordSeed.SuboticaSearchLateOnJuneTwentyFourth
        ];
        var zone = new SearchZone(included[0].Area.Center);
        var mondays = new[] { new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 8), new DateOnly(2026, 6, 15), new DateOnly(2026, 6, 22) };
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<ZoneDetailsDto>(
            $"{ZonesUrl}/{zone.Row}/{zone.Column}?from=2026-06-03&to=2026-06-24", JsonOptions);

        details!.SearchCount.Should().Be(included.Length);
        details.Weeks.Should().Equal(mondays.Select(monday => new WeeklySearchCountDto(monday,
            included.Count(search => DateOnly.FromDateTime(search.SearchedAt) >= monday
                && DateOnly.FromDateTime(search.SearchedAt) < monday.AddDays(7)))));
    }

    [Fact]
    public async Task Zones_covered_by_another_authors_tours_are_listed_as_covered_even_below_the_highlight_threshold_or_without_searches()
    {
        TourLocationSearchRecord[] searchedZoneSearches =
        [
            TourLocationSearchRecordSeed.ValjevoSearchTwoDaysAgoWithOneResult,
            TourLocationSearchRecordSeed.ValjevoSearchYesterdayWithNoResults
        ];
        var searchedZone = TourSeed.SecondExplorersPublishedValjevoFortressFromItsZone.SourceZone!;
        var zoneWithoutSearches = TourSeed.SecondExplorersPublishedValjevoParkFromAZoneWithoutSearches.SourceZone!;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var analytics = await client.GetFromJsonAsync<LocationSearchAnalyticsDto>(
            $"{AnalyticsUrl}?latitude=44.2751&longitude=19.8982&radiusKm=5&{PeriodAroundToday()}", JsonOptions);

        analytics!.Zones.Should().BeEquivalentTo(new[]
        {
            new SearchZoneDto(searchedZone.Row, searchedZone.Column, searchedZone.SouthLatitude, searchedZone.NorthLatitude,
                searchedZone.WestLongitude, searchedZone.EastLongitude, searchedZoneSearches.Length,
                searchedZoneSearches.Average(search => search.ResultCount), false, true),
            new SearchZoneDto(zoneWithoutSearches.Row, zoneWithoutSearches.Column, zoneWithoutSearches.SouthLatitude,
                zoneWithoutSearches.NorthLatitude, zoneWithoutSearches.WestLongitude, zoneWithoutSearches.EastLongitude,
                0, 0, false, true)
        });
    }

    [Fact]
    public async Task Zone_that_is_both_highlighted_and_covered_is_listed_once_with_both_marks()
    {
        TourLocationSearchRecord[] searches =
        [
            TourLocationSearchRecordSeed.FirstOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.SecondOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.ThirdOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.FourthOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.FifthOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.SixthOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.SeventhOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.EighthOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.NinthOfTenSabacSearchesTwoDaysAgoWithNoResults,
            TourLocationSearchRecordSeed.TenthOfTenSabacSearchesTwoDaysAgoWithNoResults
        ];
        var zone = TourSeed.PublishedSabacFortressFromAHighlightedZone.SourceZone!;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var analytics = await client.GetFromJsonAsync<LocationSearchAnalyticsDto>(
            $"{AnalyticsUrl}?latitude=44.7553&longitude=19.6923&radiusKm=5&{PeriodAroundToday()}", JsonOptions);

        analytics!.Zones.Should().Equal(new SearchZoneDto(zone.Row, zone.Column, zone.SouthLatitude, zone.NorthLatitude,
            zone.WestLongitude, zone.EastLongitude, searches.Length, searches.Average(search => search.ResultCount), true, true));
    }

    [Fact]
    public async Task Coverage_of_a_zone_covered_by_several_tours_splits_its_searches_at_the_earliest_publication()
    {
        TourLocationSearchRecord[] searches =
        [
            TourLocationSearchRecordSeed.SmederevoSearchThreeDaysAgo,
            TourLocationSearchRecordSeed.SmederevoSearchTwoDaysAgo,
            TourLocationSearchRecordSeed.SmederevoSearchInTwoDays
        ];
        var earliestPublishedAt = new[]
        {
            TourSeed.FirstPublishedSmederevoFortressFromItsZone.PublishedAt!.Value,
            TourSeed.SecondExplorersLaterPublishedSmederevoRiversideFromTheSameZone.PublishedAt!.Value
        }.Min();
        var zone = TourSeed.FirstPublishedSmederevoFortressFromItsZone.SourceZone!;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<ZoneDetailsDto>(
            $"{ZonesUrl}/{zone.Row}/{zone.Column}?{PeriodAroundToday()}", JsonOptions);

        details!.Coverage.Should().Be(new ZoneCoverageDto(
            ToDatabasePrecision(earliestPublishedAt),
            searches.Count(search => search.SearchedAt < earliestPublishedAt),
            searches.Count(search => search.SearchedAt >= earliestPublishedAt)));
    }

    [Fact]
    public async Task Zone_of_a_published_tour_without_a_key_point_in_it_has_no_coverage()
    {
        var zone = TourSeed.PublishedKraljevoTourFromAZoneWithoutAKeyPointInIt.SourceZone!;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<ZoneDetailsDto>(
            $"{ZonesUrl}/{zone.Row}/{zone.Column}?{PeriodAroundToday()}", JsonOptions);

        details!.Coverage.Should().BeNull();
    }

    [Fact]
    public async Task Zone_with_a_key_point_of_a_published_tour_not_created_from_it_has_no_coverage()
    {
        var keyPoint = TourSeed.PublishedBridgesWithTwoKeyPoints.KeyPoints[0];
        var zone = new SearchZone(keyPoint.Location);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<ZoneDetailsDto>(
            $"{ZonesUrl}/{zone.Row}/{zone.Column}?{PeriodAroundToday()}", JsonOptions);

        details!.Coverage.Should().BeNull();
    }

    [Fact]
    public async Task Zone_of_a_draft_tour_with_a_key_point_in_it_has_no_coverage()
    {
        var zone = TourSeed.DraftNisFortressFromItsZoneWithAKeyPointInIt.SourceZone!;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<ZoneDetailsDto>(
            $"{ZonesUrl}/{zone.Row}/{zone.Column}?{PeriodAroundToday()}", JsonOptions);

        details!.Coverage.Should().BeNull();
    }

    [Fact]
    public async Task Zone_of_a_tour_published_after_the_period_has_no_coverage()
    {
        var zone = TourSeed.FirstPublishedSmederevoFortressFromItsZone.SourceZone!;
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var details = await client.GetFromJsonAsync<ZoneDetailsDto>(
            $"{ZonesUrl}/{zone.Row}/{zone.Column}?from={yesterday.AddDays(-30):O}&to={yesterday:O}", JsonOptions);

        details!.Coverage.Should().BeNull();
    }

    [Fact]
    public async Task Area_with_a_radius_that_is_not_positive_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{AnalyticsUrl}?latitude=44.0128&longitude=20.9114&radiusKm=0&from=2026-03-02&to=2026-03-15");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_location_search_analytics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"{AnalyticsUrl}?latitude=44.0128&longitude=20.9114&radiusKm=5&from=2026-03-02&to=2026-03-15");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_location_search_analytics()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{AnalyticsUrl}?latitude=44.0128&longitude=20.9114&radiusKm=5&from=2026-03-02&to=2026-03-15");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_zone_details()
    {
        var zone = new SearchZone(TourLocationSearchRecordSeed.SuboticaSearchOnJuneFifth.Area.Center);
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"{ZonesUrl}/{zone.Row}/{zone.Column}?from=2026-06-03&to=2026-06-24");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_zone_details()
    {
        var zone = new SearchZone(TourLocationSearchRecordSeed.SuboticaSearchOnJuneFifth.Area.Center);
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"{ZonesUrl}/{zone.Row}/{zone.Column}?from=2026-06-03&to=2026-06-24");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
