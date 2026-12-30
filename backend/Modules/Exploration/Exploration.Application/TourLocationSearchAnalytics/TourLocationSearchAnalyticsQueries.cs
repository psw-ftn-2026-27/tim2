using Exploration.Application.TourLocationSearchRecords;
using Exploration.Application.Tours;
using Exploration.Domain.Locations;
using Exploration.Domain.SearchPeriods;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;

namespace Exploration.Application.TourLocationSearchAnalytics;

// Whether a zone is covered is asked of the tours created from zones; the searches are counted by the read repository.
public sealed class TourLocationSearchAnalyticsQueries
{
    private readonly ITourLocationSearchRecordReadRepository _recordReadRepository;
    private readonly ITourRepository _tourRepository;

    public TourLocationSearchAnalyticsQueries(ITourLocationSearchRecordReadRepository recordReadRepository,
        ITourRepository tourRepository)
    {
        _recordReadRepository = recordReadRepository;
        _tourRepository = tourRepository;
    }

    public async Task<LocationSearchAnalyticsDto> GetLocationSearchAnalyticsAsync(double latitude, double longitude,
        double radiusKm, DateOnly from, DateOnly to)
    {
        var area = new SearchArea(new Location(latitude, longitude), radiusKm);
        var period = new SearchPeriod(from, to);
        var tours = await _tourRepository.GetAllCreatedFromZonesAsync();
        var coveredZones = tours
            .Where(tour => tour.CoversZone(tour.SourceZone!, period))
            .Select(tour => tour.SourceZone!)
            .Distinct()
            .ToList();
        return await _recordReadRepository.GetLocationSearchAnalyticsAsync(area, period, coveredZones);
    }

    // When several tours cover the zone, the searches split at the earliest of their publications.
    public async Task<ZoneDetailsDto> GetZoneDetailsAsync(int row, int column, DateOnly from, DateOnly to)
    {
        var zone = new SearchZone(row, column);
        var period = new SearchPeriod(from, to);
        var tours = await _tourRepository.GetAllCreatedFromZonesAsync();
        var firstCoveringPublishedAt = tours
            .Where(tour => tour.CoversZone(zone, period))
            .Min(tour => tour.PublishedAt);
        return await _recordReadRepository.GetZoneDetailsAsync(zone, period, firstCoveringPublishedAt);
    }
}
