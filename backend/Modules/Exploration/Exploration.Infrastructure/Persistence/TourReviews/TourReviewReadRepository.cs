using Exploration.Application.TourBrowsing;
using Exploration.Application.TourReviews;
using Exploration.Domain.TourReviews;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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
        return ProjectToDtos(_dbContext.TourReviews.Where(review => review.TouristId == touristId && review.TourId == tourId))
            .FirstOrDefaultAsync();
    }

    public async Task<PageResult<TourReviewDto>> GetByTourAsync(Guid tourId, TourReviewSortDto sort, int page, int pageSize)
    {
        var reviews = _dbContext.TourReviews.Where(review => review.TourId == tourId);

        var totalCount = await reviews.CountAsync();
        var items = await ProjectToDtos(Sort(reviews, sort))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<TourReviewDto>(items, totalCount);
    }

    // The database counts the reviews of each rating; the average and the ratings no review has follow from those counts.
    public async Task<TourReviewStatisticsDto> GetStatisticsAsync(Guid tourId)
    {
        var counts = await _dbContext.TourReviews
            .Where(review => review.TourId == tourId)
            .GroupBy(review => review.Rating)
            .Select(group => new TourRatingCountDto(group.Key, group.Count()))
            .ToListAsync();

        var totalCount = counts.Sum(count => count.Count);
        double? averageRating = totalCount == 0 ? null : counts.Sum(count => count.Rating * count.Count) / (double)totalCount;
        var ratingCounts = Enumerable.Range(ReviewContent.MinRating, ReviewContent.MaxRating - ReviewContent.MinRating + 1)
            .Select(rating => new TourRatingCountDto(rating, counts.Where(count => count.Rating == rating).Sum(count => count.Count)))
            .ToList();

        return new TourReviewStatisticsDto(averageRating, totalCount, ratingCounts);
    }

    // The id settles every tie, so a review never moves between pages while the order stays the same.
    private static IQueryable<TourReview> Sort(IQueryable<TourReview> reviews, TourReviewSortDto sort)
    {
        var sorted = (sort.SortBy, sort.Direction) switch
        {
            (TourReviewSortField.Rating, SortDirection.Ascending) => reviews.OrderBy(review => review.Rating),
            (TourReviewSortField.Rating, _) => reviews.OrderByDescending(review => review.Rating),
            (_, SortDirection.Ascending) => reviews.OrderBy(review => review.CreatedAt),
            _ => reviews.OrderByDescending(review => review.CreatedAt)
        };
        return sorted.ThenBy(review => review.Id);
    }

    // The review number is the review's place among the tour's reviews by creation time, so every
    // viewer sees the same number for the same review, whatever the sort and the page.
    private IQueryable<TourReviewDto> ProjectToDtos(IQueryable<TourReview> reviews)
    {
        return reviews
            .Select(review => new TourReviewDto(
                review.Id,
                review.Rating,
                review.Comment,
                review.Images.Select(image => image.Url).ToList(),
                review.CreatedAt,
                review.LastModifiedAt,
                review.CompletionPercentage,
                _dbContext.TourReviews.Count(other => other.TourId == review.TourId
                    && (other.CreatedAt < review.CreatedAt
                        || (other.CreatedAt == review.CreatedAt && other.Id.CompareTo(review.Id) < 0))) + 1));
    }
}
