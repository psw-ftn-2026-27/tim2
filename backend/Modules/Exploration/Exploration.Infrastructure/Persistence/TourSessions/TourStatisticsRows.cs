using Exploration.Domain.TourSessions;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Plain rows read from the database, so the statistics are calculated without loading aggregates.
internal sealed record TourStatisticsTourRow(
    string Name,
    DateTime? PublishedAt,
    DateTime? ArchivedAt,
    List<TourStatisticsKeyPointRow> KeyPoints);

internal sealed record TourStatisticsKeyPointRow(Guid Id, int Order, string Name, double Latitude, double Longitude);

internal sealed record TourStatisticsSessionRow(
    TourSessionStatus Status,
    DateTime StartedAt,
    TimeSpan AccumulatedActiveDuration,
    List<TourStatisticsCompletionRow> Completions);

internal sealed record TourStatisticsCompletionRow(Guid KeyPointId, DateTime CompletedAt, TimeSpan? ActiveDurationAtCompletion);

internal sealed record TourStatisticsReviewRow(int Rating, DateTime CreatedAt);
