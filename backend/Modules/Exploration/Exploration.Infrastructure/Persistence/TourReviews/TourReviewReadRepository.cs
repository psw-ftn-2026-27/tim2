using Exploration.Application.TourReviewing;
using Exploration.Application.TourReviews;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourReviews;

internal sealed class TourReviewReadRepository : ITourReviewReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourReviewReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourReviewDto?> GetByTouristAndTourAsync(Guid touristId, Guid tourId)
    {
        return _dbContext.TourReviews
            .Where(review => review.TouristId == touristId && review.TourId == tourId)
            .Select(review => new TourReviewDto(
                review.Id,
                review.Rating,
                review.Comment,
                review.Images.Select(image => image.Url).ToList(),
                review.CreatedAt,
                review.LastModifiedAt,
                review.CompletionPercentage))
            .FirstOrDefaultAsync();
    }
}
