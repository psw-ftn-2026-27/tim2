using Exploration.Application.TourReviews;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingQueries
{
    private readonly ITourReviewReadRepository _reviewReadRepository;

    public TourReviewingQueries(ITourReviewReadRepository reviewReadRepository)
    {
        _reviewReadRepository = reviewReadRepository;
    }

    public Task<TourReviewDto?> GetMyReviewAsync(Guid touristId, Guid tourId)
    {
        return _reviewReadRepository.GetByTouristAndTourAsync(touristId, tourId);
    }
}
