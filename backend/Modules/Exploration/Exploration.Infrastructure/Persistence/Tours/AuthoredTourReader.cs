using Exploration.Application.TourAuthoring;
using Exploration.Application.Tours;
using Exploration.Domain.TourSessions;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Tours;

// Reads all of an author's tours with their session counts and average ratings in one query; the indicators are
// derived from those values by the three methods below, which EF calls on each row as it is read.
internal static class AuthoredTourReader
{
    public static Task<List<AuthoredTourDto>> ReadAsync(ExplorationDbContext dbContext, Guid authorId)
    {
        var sessions = dbContext.TourSessions;
        var reviews = dbContext.TourReviews;
        return dbContext.Tours
            .Where(tour => tour.AuthorId == authorId)
            .Select(tour => new AuthoredTourDto(
                tour.Id,
                tour.AuthorId,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Status,
                tour.PublishedAt,
                tour.TransportTimes.Select(time => new TransportTimeDto(time.Transport, time.Minutes)).ToList(),
                tour.RecommendedGroupSize == null ? null
                    : new RecommendedGroupSizeDto(tour.RecommendedGroupSize.Min, tour.RecommendedGroupSize.Max),
                tour.Price,
                tour.ArchivedAt,
                tour.LengthKm,
                TotalSessions(tour.Status, sessions.Count(session => session.TourId == tour.Id)),
                CompletionRate(tour.Status,
                    sessions.Count(session => session.TourId == tour.Id && session.Status == TourSessionStatus.Completed),
                    sessions.Count(session => session.TourId == tour.Id && session.Status == TourSessionStatus.Abandoned)),
                AverageRating(tour.Status, reviews.Where(review => review.TourId == tour.Id).Average(review => (double?)review.Rating))))
            .ToListAsync();
    }

    // Every started session counts, whatever its status (P2); a draft has no sessions to count.
    private static int? TotalSessions(TourStatus status, int sessionCount)
    {
        return status == TourStatus.Draft ? null : sessionCount;
    }

    // Active sessions have no outcome yet, so only completed and abandoned ones count (P3),
    // and without any of them there is not enough data for a rate (P4).
    private static double? CompletionRate(TourStatus status, int completedCount, int abandonedCount)
    {
        if (status == TourStatus.Draft || completedCount + abandonedCount == 0)
        {
            return null;
        }

        return completedCount * 100.0 / (completedCount + abandonedCount);
    }

    // The average of all the tour's ratings (P4), which the database leaves null when there are none;
    // like the other indicators, a draft has none.
    private static double? AverageRating(TourStatus status, double? averageRating)
    {
        return status == TourStatus.Draft ? null : averageRating;
    }
}
