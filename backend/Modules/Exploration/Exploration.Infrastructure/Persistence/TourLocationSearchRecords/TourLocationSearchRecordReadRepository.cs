using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Application.TourLocationSearchRecords;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourLocationSearchRecords;

// Reads the rows the analytics need; LocationSearchAnalyticsCalculator derives the numbers from them.
internal sealed class TourLocationSearchRecordReadRepository : ITourLocationSearchRecordReadRepository
{
    // A zone reaches about 0.71 km, half its diagonal, from its middle. Searches up to 2 km outside the area
    // are read as well, so that a zone whose middle is in the area counts the searches beyond the area too.
    private const double ZoneReachKm = 2;
    // Rows of a zone are read with this margin, so rounding at a zone border never leaves a search out.
    private const double ZoneMarginInDegrees = 0.0001;
    private const double EarthRadiusKm = 6371;
    private const double RadiansPerDegree = Math.PI / 180;
    private const double KmPerDegreeOfLatitude = 111;
    // Near a pole a degree of longitude is almost no distance; this keeps the box from dividing by zero.
    private const double MinLatitudeCosine = 0.01;

    private readonly ExplorationDbContext _dbContext;

    public TourLocationSearchRecordReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LocationSearchAnalyticsDto> GetLocationSearchAnalyticsAsync(SearchArea area, SearchPeriod period)
    {
        var nearby = await ProjectToRows(NearArea(InPeriod(period), area)).ToListAsync();
        var zoneTours = await ProjectToZoneTourRows(WithKeyPointNearArea(PublishedFromAZoneInPeriod(period), area))
            .ToListAsync();
        return LocationSearchAnalyticsCalculator.CalculateForArea(area, nearby, zoneTours);
    }

    public async Task<ZoneDetailsDto> GetZoneDetailsAsync(SearchZone zone, SearchPeriod period)
    {
        var nearby = await ProjectToRows(NearZone(InPeriod(period), zone)).ToListAsync();
        var zoneTours = await ProjectToZoneTourRows(PublishedFromAZoneInPeriod(period)
                .Where(tour => tour.SourceZone!.Row == zone.Row && tour.SourceZone.Column == zone.Column))
            .ToListAsync();
        return LocationSearchAnalyticsCalculator.CalculateForZone(zone, nearby, period, zoneTours);
    }

    // Whole UTC days: from midnight of the first day, included, to midnight after the last day, excluded (P3).
    private IQueryable<TourLocationSearchRecord> InPeriod(SearchPeriod period)
    {
        var (start, end) = Bounds(period);
        return _dbContext.TourLocationSearchRecords.Where(record => record.SearchedAt >= start && record.SearchedAt < end);
    }

    // Tours of any author that were created from a zone and published on a day of the period (P1, P2, P6).
    // A tour archived later still counts, because it was published in the period.
    private IQueryable<Tour> PublishedFromAZoneInPeriod(SearchPeriod period)
    {
        var (start, end) = Bounds(period);
        return _dbContext.Tours.Where(tour =>
            tour.SourceZone != null && tour.PublishedAt >= start && tour.PublishedAt < end);
    }

    // A covering tour has a key point in a zone whose middle is in the area, so its key point lies at most
    // ZoneReachKm beyond the area. This rough box only keeps far tours out; the calculator decides exactly.
    private static IQueryable<Tour> WithKeyPointNearArea(IQueryable<Tour> tours, SearchArea area)
    {
        var reachInDegrees = (area.RadiusKm + ZoneReachKm) / KmPerDegreeOfLatitude;
        var south = area.Center.Latitude - reachInDegrees;
        var north = area.Center.Latitude + reachInDegrees;
        var longitudeReach = reachInDegrees / Math.Max(Math.Cos(area.Center.Latitude * RadiansPerDegree), MinLatitudeCosine);
        var west = area.Center.Longitude - longitudeReach;
        var east = area.Center.Longitude + longitudeReach;

        return tours.Where(tour => tour.KeyPoints.Any(keyPoint =>
            keyPoint.Location.Latitude >= south && keyPoint.Location.Latitude <= north &&
            keyPoint.Location.Longitude >= west && keyPoint.Location.Longitude <= east));
    }

    private static (DateTime Start, DateTime End) Bounds(SearchPeriod period)
    {
        return (period.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            period.To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }

    // Great-circle distance by the haversine formula, written with Math calls so that it runs in the database.
    // Math.Min keeps rounding from pushing the arcsine argument above 1 for points on opposite sides of the Earth.
    private static IQueryable<TourLocationSearchRecord> NearArea(IQueryable<TourLocationSearchRecord> records, SearchArea area)
    {
        var centerLatitude = area.Center.Latitude * RadiansPerDegree;
        var centerLongitude = area.Center.Longitude * RadiansPerDegree;
        var centerLatitudeCosine = Math.Cos(centerLatitude);
        var reachKm = area.RadiusKm + ZoneReachKm;

        return records.Where(record =>
            2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(
                Math.Pow(Math.Sin((record.Area.Center.Latitude * RadiansPerDegree - centerLatitude) / 2), 2) +
                centerLatitudeCosine * Math.Cos(record.Area.Center.Latitude * RadiansPerDegree) *
                Math.Pow(Math.Sin((record.Area.Center.Longitude * RadiansPerDegree - centerLongitude) / 2), 2))))
            <= reachKm);
    }

    private static IQueryable<TourLocationSearchRecord> NearZone(IQueryable<TourLocationSearchRecord> records, SearchZone zone)
    {
        var south = zone.SouthLatitude - ZoneMarginInDegrees;
        var north = zone.NorthLatitude + ZoneMarginInDegrees;
        var west = zone.WestLongitude - ZoneMarginInDegrees;
        var east = zone.EastLongitude + ZoneMarginInDegrees;

        return records.Where(record =>
            record.Area.Center.Latitude >= south && record.Area.Center.Latitude <= north &&
            record.Area.Center.Longitude >= west && record.Area.Center.Longitude <= east);
    }

    private static IQueryable<LocationSearchRow> ProjectToRows(IQueryable<TourLocationSearchRecord> records)
    {
        return records.Select(record => new LocationSearchRow(
            record.Area.Center.Latitude,
            record.Area.Center.Longitude,
            record.ResultCount,
            record.Difficulties,
            record.Tags,
            record.MinPrice,
            record.MaxPrice,
            record.SearchedAt));
    }

    // Only the current key points are read, so coverage follows the tour as it is now (P3).
    private static IQueryable<ZoneTourRow> ProjectToZoneTourRows(IQueryable<Tour> tours)
    {
        return tours.Select(tour => new ZoneTourRow(
            tour.SourceZone!.Row,
            tour.SourceZone.Column,
            tour.PublishedAt!.Value,
            tour.KeyPoints
                .Select(keyPoint => new KeyPointLocationRow(keyPoint.Location.Latitude, keyPoint.Location.Longitude))
                .ToList()));
    }
}
