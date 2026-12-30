using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Domain.Locations;
using Exploration.Domain.SearchZones;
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
    public static LocationSearchAnalyticsDto CalculateForArea(SearchArea area, List<LocationSearchRow> nearby,
        List<ZoneTourRow> zoneTours)
    {
        var coveredZones = zoneTours.Where(CoversItsZone).Select(SourceZoneOf).Distinct().ToList();

        var inArea = nearby.Where(search => IsInArea(area, search.Latitude, search.Longitude)).ToList();

        return new LocationSearchAnalyticsDto(
            inArea.Count,
            AverageResultCount(inArea),
            MostCommonDifficulties(inArea),
            MostCommonTags(inArea),
            MostCommonPriceRanges(inArea),
            Zones(area, nearby, coveredZones));
    }

    // The rows may reach a little beyond the zone; the zone itself decides which of them it holds (P2).
    // The zone tours are those created from this zone; when several cover it, the earliest publication splits
    // the searches (P5).
    public static ZoneDetailsDto CalculateForZone(SearchZone zone, List<LocationSearchRow> nearby, SearchPeriod period,
        List<ZoneTourRow> zoneTours)
    {
        var inZone = nearby.Where(search => ZoneOf(search) == zone).ToList();
        var firstCoveringPublishedAt = zoneTours
            .Where(CoversItsZone)
            .Select(tour => (DateTime?)tour.PublishedAt)
            .Min();

        return new ZoneDetailsDto(
            inZone.Count,
            MostCommonDifficulties(inZone),
            MostCommonTags(inZone),
            Weeks(inZone, period),
            Coverage(inZone, firstCoveringPublishedAt));
    }

    // Searches with no results count too (P4).
    private static double? AverageResultCount(List<LocationSearchRow> searches)
    {
        return searches.Count == 0 ? null : searches.Average(search => search.ResultCount);
    }

    // The highlighted and the covered zones, each once, whether or not it has searches.
    // Only zones whose middle is in the area are shown, ordered by row and then by column.
    private static List<SearchZoneDto> Zones(SearchArea area, List<LocationSearchRow> nearby, List<SearchZone> coveredZones)
    {
        var searchesByZone = nearby.GroupBy(ZoneOf).ToDictionary(zone => zone.Key, zone => zone.ToList());

        return searchesByZone.Keys
            .Union(coveredZones)
            .Where(zone => IsInArea(area, (zone.SouthLatitude + zone.NorthLatitude) / 2,
                (zone.WestLongitude + zone.EastLongitude) / 2))
            .Select(zone => ToZone(zone, searchesByZone.GetValueOrDefault(zone, []), coveredZones.Contains(zone)))
            .Where(zone => zone.IsHighlighted || zone.IsCovered)
            .OrderBy(zone => zone.Row)
            .ThenBy(zone => zone.Column)
            .ToList();
    }

    // A zone is highlighted from 10 searches on, when they found fewer than 3 tours on average (P6).
    private static bool IsHighlighted(int searchCount, double averageResultCount)
    {
        return searchCount >= HighlightedZoneMinSearchCount && averageResultCount < HighlightedZoneResultCountLimit;
    }

    // A zone without searches, which is shown only when it is covered, has an average of 0.
    private static SearchZoneDto ToZone(SearchZone zone, List<LocationSearchRow> searches, bool isCovered)
    {
        var averageResultCount = searches.Count == 0 ? 0 : searches.Average(search => search.ResultCount);

        return new SearchZoneDto(
            zone.Row,
            zone.Column,
            zone.SouthLatitude,
            zone.NorthLatitude,
            zone.WestLongitude,
            zone.EastLongitude,
            searches.Count,
            averageResultCount,
            IsHighlighted(searches.Count, averageResultCount),
            isCovered);
    }

    // The searches before the first publication of a covering tour, and those from it to the end of the period.
    private static ZoneCoverageDto? Coverage(List<LocationSearchRow> searches, DateTime? firstCoveringPublishedAt)
    {
        if (firstCoveringPublishedAt is null)
        {
            return null;
        }

        var publishedAt = firstCoveringPublishedAt.Value;
        return new ZoneCoverageDto(
            publishedAt,
            searches.Count(search => search.SearchedAt < publishedAt),
            searches.Count(search => search.SearchedAt >= publishedAt));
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
    private static List<WeeklySearchCountDto> Weeks(List<LocationSearchRow> searches, SearchPeriod period)
    {
        var weeks = new List<WeeklySearchCountDto>();
        for (var weekStart = MondayOf(period.From); weekStart <= period.To; weekStart = weekStart.AddDays(7))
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

    // The rows hold only tours created from a zone and published in the period; such a tour covers its zone when at
    // least one of its current key points lies in that zone (P1, P3).
    private static bool CoversItsZone(ZoneTourRow tour)
    {
        var sourceZone = SourceZoneOf(tour);
        return tour.KeyPoints.Any(keyPoint =>
            new SearchZone(new Location(keyPoint.Latitude, keyPoint.Longitude)) == sourceZone);
    }

    private static SearchZone SourceZoneOf(ZoneTourRow tour)
    {
        return new SearchZone(tour.Row, tour.Column);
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
