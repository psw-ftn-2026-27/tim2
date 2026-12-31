using Exploration.Application.TourLocationSearchRecords;
using Exploration.Domain.Locations;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;

namespace Exploration.Application.TourLocationSearchAnalytics;

public sealed class TourLocationSearchAnalyticsQueries
{
    private readonly ITourLocationSearchRecordReadRepository _recordReadRepository;

    public TourLocationSearchAnalyticsQueries(ITourLocationSearchRecordReadRepository recordReadRepository)
    {
        _recordReadRepository = recordReadRepository;
    }

    public Task<LocationSearchAnalyticsDto> GetLocationSearchAnalyticsAsync(double latitude, double longitude,
        double radiusKm, DateOnly from, DateOnly to)
    {
        var area = new SearchArea(new Location(latitude, longitude), radiusKm);
        return _recordReadRepository.GetLocationSearchAnalyticsAsync(area, new SearchPeriod(from, to));
    }

    public Task<ZoneDetailsDto> GetZoneDetailsAsync(int row, int column, DateOnly from, DateOnly to)
    {
        return _recordReadRepository.GetZoneDetailsAsync(new SearchZone(row, column), new SearchPeriod(from, to));
    }
}
