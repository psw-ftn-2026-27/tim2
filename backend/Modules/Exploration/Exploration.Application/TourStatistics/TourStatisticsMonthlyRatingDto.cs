namespace Exploration.Application.TourStatistics;

// The average rating of the reviews left in one month; null when the month has no reviews (P3).
public sealed record TourStatisticsMonthlyRatingDto(
    int Year,
    int Month,
    double? AverageRating);
