using Exploration.Application.TourStatistics;
using Exploration.Domain.TourSessions;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Only sessions with a known outcome feed arrivals, percentages and averages (P3, P5), and without
// such sessions percentages and averages stay null (P11).
internal static class TourStatisticsCalculator
{
    // All sessions count as started (P2).
    public static TourStatisticsDto Calculate(TourStatisticsTourRow tour, List<TourStatisticsSessionRow> sessions,
        List<TourStatisticsReviewRow> reviews)
    {
        var abandonmentPoints = AbandonmentPoints(tour, sessions);
        var ratings = RatingStatistics(tour, reviews);

        return new TourStatisticsDto(
            tour.Name,
            sessions.Count,
            sessions.Count(session => session.Status == TourSessionStatus.Completed),
            abandonmentPoints.Count,
            sessions.Count(session => session.Status == TourSessionStatus.Active),
            AverageCompletionSeconds(sessions),
            abandonmentPoints.Count(keyPointId => keyPointId is null),
            KeyPointStatistics(tour, sessions, abandonmentPoints),
            ratings.AverageRating,
            ratings.MonthlyRatings);
    }

    // The months run from the month of publishing to the current month, or to the month of archiving;
    // a draft was never published, so it has neither months nor reviews.
    private static TourRatingStatistics RatingStatistics(TourStatisticsTourRow tour, List<TourStatisticsReviewRow> reviews)
    {
        return tour.PublishedAt is null
            ? new TourRatingStatistics(null, [])
            : TourRatingCalculator.Calculate(reviews, tour.PublishedAt.Value, tour.ArchivedAt ?? DateTime.UtcNow);
    }

    // An abandoned session is abandoned after the last key point it reached, or before the first one (P7, P10).
    private static List<Guid?> AbandonmentPoints(TourStatisticsTourRow tour, List<TourStatisticsSessionRow> sessions)
    {
        return sessions
            .Where(session => session.Status == TourSessionStatus.Abandoned)
            .Select(session => LastReachedKeyPoint(session, tour.KeyPoints)?.Id)
            .ToList();
    }

    // The average duration comes only from completed sessions (P4) and, as in the session history, counts only
    // the time a session was active, so the pause before a resume is left out.
    private static double? AverageCompletionSeconds(List<TourStatisticsSessionRow> sessions)
    {
        var completed = sessions.Where(session => session.Status == TourSessionStatus.Completed).ToList();
        return completed.Count == 0
            ? null
            : completed.Average(session => session.AccumulatedActiveDuration.TotalSeconds);
    }

    private static List<TourStatisticsKeyPointDto> KeyPointStatistics(
        TourStatisticsTourRow tour, List<TourStatisticsSessionRow> sessions, List<Guid?> abandonmentPoints)
    {
        var finished = sessions.Where(session => session.Status != TourSessionStatus.Active).ToList();
        var abandonmentsPerKeyPoint = abandonmentPoints
            .Where(keyPointId => keyPointId is not null)
            .GroupBy(keyPointId => keyPointId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());
        var mostAbandonments = abandonmentsPerKeyPoint.Values.DefaultIfEmpty(0).Max();

        return tour.KeyPoints
            .Select(keyPoint => ToKeyPointStatistics(keyPoint, tour.KeyPoints, finished,
                IsMostCommonAbandonmentPoint(abandonmentsPerKeyPoint.GetValueOrDefault(keyPoint.Id), mostAbandonments)))
            .ToList();
    }

    // Every key point tied for the most abandonments is marked; when no session was abandoned after
    // a key point, none is marked (P8, P9).
    private static bool IsMostCommonAbandonmentPoint(int abandonments, int mostAbandonments)
    {
        return abandonments > 0 && abandonments == mostAbandonments;
    }

    private static TourStatisticsKeyPointDto ToKeyPointStatistics(TourStatisticsKeyPointRow keyPoint,
        List<TourStatisticsKeyPointRow> keyPoints, List<TourStatisticsSessionRow> finished, bool isMostCommonAbandonmentPoint)
    {
        var arrived = finished
            .Where(session => session.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
            .ToList();

        return new TourStatisticsKeyPointDto(
            keyPoint.Id,
            keyPoint.Order,
            keyPoint.Name,
            keyPoint.Latitude,
            keyPoint.Longitude,
            arrived.Count,
            finished.Count == 0 ? null : arrived.Count * 100.0 / finished.Count,
            arrived.Count == 0 ? null : arrived.Average(session => SecondsFromPreviousKeyPoint(session, keyPoint, keyPoints)),
            isMostCommonAbandonmentPoint);
    }

    // For the first key point the time is measured from the start of the session (P6), where the duration is zero.
    // The difference of the durations kept at both key points leaves out the pause before a resume; a key point
    // reached before durations were kept has none, and then the difference of the arrival times is used.
    private static double SecondsFromPreviousKeyPoint(TourStatisticsSessionRow session, TourStatisticsKeyPointRow keyPoint,
        List<TourStatisticsKeyPointRow> keyPoints)
    {
        var earlierKeyPoints = keyPoints.Where(earlier => earlier.Order < keyPoint.Order).ToList();
        var previousKeyPoint = LastReachedKeyPoint(session, earlierKeyPoints);
        var completion = Completion(session, keyPoint);
        var previousCompletion = previousKeyPoint is null ? null : Completion(session, previousKeyPoint);

        var previousDuration = previousCompletion is null ? TimeSpan.Zero : previousCompletion.ActiveDurationAtCompletion;
        if (completion.ActiveDurationAtCompletion is not null && previousDuration is not null)
        {
            return (completion.ActiveDurationAtCompletion.Value - previousDuration.Value).TotalSeconds;
        }

        var previousTime = previousCompletion?.CompletedAt ?? session.StartedAt;
        return (completion.CompletedAt - previousTime).TotalSeconds;
    }

    private static TourStatisticsKeyPointRow? LastReachedKeyPoint(TourStatisticsSessionRow session,
        List<TourStatisticsKeyPointRow> keyPoints)
    {
        return keyPoints
            .Where(keyPoint => session.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
            .MaxBy(keyPoint => keyPoint.Order);
    }

    private static TourStatisticsCompletionRow Completion(TourStatisticsSessionRow session, TourStatisticsKeyPointRow keyPoint)
    {
        return session.Completions.First(completion => completion.KeyPointId == keyPoint.Id);
    }
}
