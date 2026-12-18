using Exploration.Application.TourBrowsing;
using Shared.Domain;

namespace Exploration.Application.TourReviews;

public interface ITourReviewReadRepository
{
    Task<TourReviewDto?> GetByTouristAndTourAsync(Guid touristId, Guid tourId);
    Task<PageResult<TourReviewDto>> GetByTourAsync(Guid tourId, TourReviewSortDto sort, int page, int pageSize);
    Task<TourReviewStatisticsDto> GetStatisticsAsync(Guid tourId);
}
