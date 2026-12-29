using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Domain.TourLocationSearchRecords;

namespace Exploration.Application.TourLocationSearchRecords;

// A period covers whole UTC days, from the first day to the last day, both included.
public interface ITourLocationSearchRecordReadRepository
{
    Task<LocationSearchAnalyticsDto> GetLocationSearchAnalyticsAsync(SearchArea area, DateOnly from, DateOnly to);
    Task<ZoneDetailsDto> GetZoneDetailsAsync(SearchZone zone, DateOnly from, DateOnly to);
}
