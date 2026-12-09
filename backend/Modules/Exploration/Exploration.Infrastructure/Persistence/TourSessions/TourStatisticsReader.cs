using Exploration.Application.TourStatistics;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Reads the rows the statistics of one tour need; TourStatisticsCalculator derives the numbers from them.
internal static class TourStatisticsReader
{
    // The tour is found only for its author (P1).
    public static async Task<TourStatisticsDto?> ReadAsync(ExplorationDbContext dbContext, Guid tourId, Guid authorId)
    {
        var tour = await ReadTourAsync(dbContext, tourId, authorId);
        if (tour is null)
        {
            return null;
        }

        var sessions = await TourActivityReader.ReadSessionsAsync(dbContext, tourId);
        var reviews = await TourActivityReader.ReadReviewsAsync(dbContext, tourId);
        return TourStatisticsCalculator.Calculate(tour, sessions, reviews);
    }

    private static Task<TourStatisticsTourRow?> ReadTourAsync(ExplorationDbContext dbContext, Guid tourId, Guid authorId)
    {
        return dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => new TourStatisticsTourRow(
                tour.Name,
                tour.PublishedAt,
                tour.ArchivedAt,
                tour.KeyPoints
                    .OrderBy(keyPoint => keyPoint.Order)
                    .Select(keyPoint => new TourStatisticsKeyPointRow(
                        keyPoint.Id,
                        keyPoint.Order,
                        keyPoint.Name,
                        keyPoint.Location.Latitude,
                        keyPoint.Location.Longitude))
                    .ToList()))
            .FirstOrDefaultAsync();
    }
}
