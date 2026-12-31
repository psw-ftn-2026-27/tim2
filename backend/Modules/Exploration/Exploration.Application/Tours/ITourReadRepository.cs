using Exploration.Application.KeyPointAuthoring;
using Exploration.Application.PreferredRegionManagement;
using Exploration.Application.TourAuthoring;
using Exploration.Contracts;
using Exploration.Application.TourBrowsing;
using Exploration.Domain.Regions;
using Exploration.Domain.TourLocationSearchRecords;
using Exploration.Domain.Tours;
using Shared.Domain;

namespace Exploration.Application.Tours;

public interface ITourReadRepository
{
    Task<List<AuthoredTourDto>> GetByAuthorAsync(Guid authorId);
    Task<PageResult<TourDto>> GetPublishedAsync(TourSearchDto search, int page, int pageSize);
    Task<PageResult<LocatedTourDto>> GetPublishedByLocationAsync(SearchArea area, TourSearchDto search, int page, int pageSize);
    Task<PageResult<TourFirstKeyPointDto>> GetPublishedByFirstKeyPointAsync(RegionArea area, int page, int pageSize);
    Task<PublishedTourSummary?> GetPublishedSummaryAsync(Guid id);
    Task<List<PublishedTourSummary>> GetPublishedSummariesByAuthorAsync(Guid authorId);
    Task<List<PublishedTourSummary>> GetPublishedSummariesAsync();
    Task<List<TourDuration>> GetDurationsByAuthorAsync(Guid authorId);
    Task<List<FeaturedTourDto>> GetFeaturedAsync(int count);
    Task<TourKeyPointsDto?> GetKeyPointsAsync(Guid tourId, Guid authorId);
    Task<TourAccessDto?> GetAccessAsync(Guid tourId);
    Task<TourDetailsDto?> GetDetailsAsync(Guid tourId, bool isPurchased, bool isOwnTour);
}
