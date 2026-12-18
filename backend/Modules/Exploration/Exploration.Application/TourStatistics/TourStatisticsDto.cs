namespace Exploration.Application.TourStatistics;

public sealed record TourStatisticsDto(
    string TourName,
    int StartedCount,
    int CompletedCount,
    int AbandonedCount,
    int ActiveCount,
    double? AverageCompletionSeconds,
    int AbandonedBeforeFirstKeyPointCount,
    List<TourStatisticsKeyPointDto> KeyPoints,
    double? AverageRating,
    List<TourStatisticsMonthlyRatingDto> MonthlyRatings);
