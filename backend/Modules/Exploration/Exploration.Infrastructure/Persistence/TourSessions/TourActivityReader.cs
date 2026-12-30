using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Reads what tourists did on one tour, their sessions and their reviews, as rows for TourStatisticsCalculator.
// Kept apart from TourStatisticsReader so that neither reader couples to too many types.
internal static class TourActivityReader
{
    public static Task<List<TourStatisticsSessionRow>> ReadSessionsAsync(ExplorationDbContext dbContext, Guid tourId)
    {
        return dbContext.TourSessions
            .Where(session => session.TourId == tourId)
            .Select(session => new TourStatisticsSessionRow(
                session.Status,
                session.StartedAt,
                session.AccumulatedActiveDuration,
                session.CompletedKeyPoints
                    .Select(completion => new TourStatisticsCompletionRow(
                        completion.KeyPointId, completion.CompletedAt, completion.ActiveDurationAtCompletion))
                    .ToList()))
            .ToListAsync();
    }

    // Each review brings only its current rating and the time it was left (P2).
    public static Task<List<TourStatisticsReviewRow>> ReadReviewsAsync(ExplorationDbContext dbContext, Guid tourId)
    {
        return dbContext.TourReviews
            .Where(review => review.TourId == tourId)
            .Select(review => new TourStatisticsReviewRow(review.Rating, review.CreatedAt))
            .ToListAsync();
    }
}
