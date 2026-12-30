using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Application.TourLocationSearchRecords;
using Exploration.Domain.SearchPeriods;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;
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

    private readonly ExplorationDbContext _dbContext;

    public TourLocationSearchRecordReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LocationSearchAnalyticsDto> GetLocationSearchAnalyticsAsync(SearchArea area, SearchPeriod period,
        List<SearchZone> coveredZones)
    {
        var nearby = await ProjectToRows(NearArea(InPeriod(period), area)).ToListAsync();
        return LocationSearchAnalyticsCalculator.CalculateForArea(area, nearby, coveredZones);
    }

    public async Task<ZoneDetailsDto> GetZoneDetailsAsync(SearchZone zone, SearchPeriod period,
        DateTime? firstCoveringPublishedAt)
    {
        var nearby = await ProjectToRows(NearZone(InPeriod(period), zone)).ToListAsync();
        return LocationSearchAnalyticsCalculator.CalculateForZone(zone, nearby, period, firstCoveringPublishedAt);
    }

    // Whole UTC days: from midnight of the first day, included, to midnight after the last day, excluded (P3).
    private IQueryable<TourLocationSearchRecord> InPeriod(SearchPeriod period)
    {
        var start = period.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = period.To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        return _dbContext.TourLocationSearchRecords.Where(record => record.SearchedAt >= start && record.SearchedAt < end);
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
}
