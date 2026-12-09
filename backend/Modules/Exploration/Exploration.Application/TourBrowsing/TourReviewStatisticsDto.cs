namespace Exploration.Application.TourBrowsing;

// AverageRating is null while the tour has no reviews. RatingCounts lists every rating from 1 to 5, also those
// no review has.
public sealed record TourReviewStatisticsDto(
    double? AverageRating,
    int TotalCount,
    List<TourRatingCountDto> RatingCounts);
