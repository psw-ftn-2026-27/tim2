using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Domain.Locations;
using Exploration.Domain.TourLocationSearchRecords;

namespace Exploration.Infrastructure.Persistence.TourLocationSearchRecords;

// Derives the analytics from rows that are already restricted to the period (P3).
internal static class LocationSearchAnalyticsCalculator
{
    private const int MostCommonCount = 3;
    private const int HighlightedZoneMinSearchCount = 10;
    private const double HighlightedZoneResultCountLimit = 3;

    // The rows reach a little beyond the area, so that a zone whose middle is in the area counts all its searches.
    // A search belongs to the area by its center point alone, whatever its own radius (P1).
    public static LocationSearchAnalyticsDto CalculateForArea(SearchArea area, List<LocationSearchRow> nearby)
    {
        var inArea = nearby.Where(search => IsInArea(area, search.Latitude, search.Longitude)).ToList();

        return new LocationSearchAnalyticsDto(
            inArea.Count,
            AverageResultCount(inArea),
            MostCommonDifficulties(inArea),
            MostCommonTags(inArea),
            MostCommonPriceRanges(inArea),
            HighlightedZones(area, nearby));
    }

    // The rows may reach a little beyond the zone; the zone itself decides which of them it holds (P2).
    public static ZoneDetailsDto CalculateForZone(SearchZone zone, List<LocationSearchRow> nearby, DateOnly from, DateOnly to)
    {
        var inZone = nearby.Where(search => ZoneOf(search) == zone).ToList();

        return new ZoneDetailsDto(
            inZone.Count,
            MostCommonDifficulties(inZone),
            MostCommonTags(inZone),
            Weeks(inZone, from, to));
    }

    // Searches with no results count too (P4).
    private static double? AverageResultCount(List<LocationSearchRow> searches)
    {
        return searches.Count == 0 ? null : searches.Average(search => search.ResultCount);
    }

    // Only zones whose middle is in the area are shown, ordered by row and then by column.
    private static List<SearchZoneDto> HighlightedZones(SearchArea area, List<LocationSearchRow> nearby)
    {
        return nearby
            .GroupBy(ZoneOf)
            .Where(zone => IsInArea(area, (zone.Key.SouthLatitude + zone.Key.NorthLatitude) / 2,
                (zone.Key.WestLongitude + zone.Key.EastLongitude) / 2))
            .Select(zone => ToZone(zone.Key, zone.ToList()))
            .Where(IsHighlighted)
            .OrderBy(zone => zone.Row)
            .ThenBy(zone => zone.Column)
            .ToList();
    }

    // A zone is highlighted from 10 searches on, when they found fewer than 3 tours on average (P6).
    private static bool IsHighlighted(SearchZoneDto zone)
    {
        return zone.SearchCount >= HighlightedZoneMinSearchCount && zone.AverageResultCount < HighlightedZoneResultCountLimit;
    }

    private static SearchZoneDto ToZone(SearchZone zone, List<LocationSearchRow> searches)
    {
        return new SearchZoneDto(
            zone.Row,
            zone.Column,
            zone.SouthLatitude,
            zone.NorthLatitude,
            zone.WestLongitude,
            zone.EastLongitude,
            searches.Count,
            searches.Average(search => search.ResultCount));
    }

    // Each distinct difficulty counts once per search, and a search without one counts for none (P5).
    // Ties go from the easier difficulty to the harder one.
    private static List<DifficultyCountDto> MostCommonDifficulties(List<LocationSearchRow> searches)
    {
        return searches
            .SelectMany(search => search.Difficulties.Distinct())
            .GroupBy(difficulty => difficulty)
            .Select(group => new DifficultyCountDto(group.Key, group.Count()))
            .OrderByDescending(count => count.SearchCount)
            .ThenBy(count => count.Difficulty)
            .Take(MostCommonCount)
            .ToList();
    }

    // Tags are compared exactly as stored, so tags that differ only in case count separately (P5).
    // Ties go alphabetically, by character code, so the order does not depend on the server's culture.
    private static List<TagCountDto> MostCommonTags(List<LocationSearchRow> searches)
    {
        return searches
            .SelectMany(search => search.Tags.Distinct())
            .GroupBy(tag => tag)
            .Select(group => new TagCountDto(group.Key, group.Count()))
            .OrderByDescending(count => count.SearchCount)
            .ThenBy(count => count.Tag, StringComparer.Ordinal)
            .Take(MostCommonCount)
            .ToList();
    }

    // A range is the pair of the lowest and the highest price; a search with neither counts for none (P5).
    // Ties go by the lowest price and then by the highest, where a missing lowest price comes first
    // and a missing highest price comes last, as a range without that limit.
    private static List<PriceRangeCountDto> MostCommonPriceRanges(List<LocationSearchRow> searches)
    {
        return searches
            .Where(search => search.MinPrice is not null || search.MaxPrice is not null)
            .GroupBy(search => (search.MinPrice, search.MaxPrice))
            .Select(group => new PriceRangeCountDto(group.Key.MinPrice, group.Key.MaxPrice, group.Count()))
            .OrderByDescending(count => count.SearchCount)
            .ThenBy(count => count.MinPrice ?? int.MinValue)
            .ThenBy(count => count.MaxPrice ?? int.MaxValue)
            .Take(MostCommonCount)
            .ToList();
    }

    // Every week of the period, in order, including weeks without searches (P8).
    // A period that ends before it starts has no searches, and no weeks either.
    private static List<WeeklySearchCountDto> Weeks(List<LocationSearchRow> searches, DateOnly from, DateOnly to)
    {
        var weeks = new List<WeeklySearchCountDto>();
        if (from > to)
        {
            return weeks;
        }

        for (var weekStart = MondayOf(from); weekStart <= to; weekStart = weekStart.AddDays(7))
        {
            var monday = weekStart;
            var searchCount = searches.Count(search => MondayOf(DateOnly.FromDateTime(search.SearchedAt)) == monday);
            weeks.Add(new WeeklySearchCountDto(monday, searchCount));
        }
        return weeks;
    }

    private static DateOnly MondayOf(DateOnly day)
    {
        var daysSinceMonday = ((int)day.DayOfWeek + 6) % 7;
        return day.AddDays(-daysSinceMonday);
    }

    private static SearchZone ZoneOf(LocationSearchRow search)
    {
        return new SearchZone(new Location(search.Latitude, search.Longitude));
    }

    private static bool IsInArea(SearchArea area, double latitude, double longitude)
    {
        return area.Center.DistanceInMetersTo(new Location(latitude, longitude)) <= area.RadiusKm * 1000;
    }
}
