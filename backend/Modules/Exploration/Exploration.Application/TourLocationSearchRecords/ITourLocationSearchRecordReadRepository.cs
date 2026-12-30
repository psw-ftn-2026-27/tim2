using Exploration.Application.TourLocationSearchAnalytics;
using Exploration.Domain.SearchPeriods;
using Exploration.Domain.SearchZones;
using Exploration.Domain.TourLocationSearchRecords;

namespace Exploration.Application.TourLocationSearchRecords;

public interface ITourLocationSearchRecordReadRepository
{
    Task<LocationSearchAnalyticsDto> GetLocationSearchAnalyticsAsync(SearchArea area, SearchPeriod period,
        List<SearchZone> coveredZones);
    Task<ZoneDetailsDto> GetZoneDetailsAsync(SearchZone zone, SearchPeriod period, DateTime? firstCoveringPublishedAt);
}
