namespace Exploration.Application.TourSessionHistory;

// The figures of all the tourist's sessions, not of one page of the history. Without completed sessions there is
// no average duration and no favorite tag.
public sealed record TourSessionStatisticsDto(
    int CompletedCount,
    int AbandonedCount,
    double CompletionPercentage,
    double TraveledKilometers,
    double? AverageCompletionSeconds,
    List<string> FavoriteTags);
