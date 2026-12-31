using Exploration.Application.TourSessionHistory;
using Exploration.Domain.TourSessions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSessions;

// Adds up all of a tourist's sessions in the database, without loading aggregates.
internal static class TourSessionStatisticsReader
{
    private const int FavoriteTagCount = 3;

    // Active sessions count only toward the traveled distance (P1, P2); the average and the tags come from
    // completed sessions (P3, P4). A tourist without sessions gets zeros (P5).
    public static async Task<TourSessionStatisticsDto> ReadAsync(ExplorationDbContext dbContext, Guid touristId)
    {
        var sessions = dbContext.TourSessions.Where(session => session.TouristId == touristId);
        var completed = sessions.Where(session => session.Status == TourSessionStatus.Completed);

        var completedCount = await completed.CountAsync();
        var abandonedCount = await sessions.CountAsync(session => session.Status == TourSessionStatus.Abandoned);
        var traveledMeters = await sessions.SumAsync(session => session.TraveledMeters);
        var averageCompletionSeconds = await completed
            .Select(session => (double?)session.AccumulatedActiveDuration.TotalSeconds)
            .AverageAsync();
        var favoriteTags = await FavoriteTagsAsync(dbContext, completed);

        var finishedCount = completedCount + abandonedCount;
        return new TourSessionStatisticsDto(
            completedCount,
            abandonedCount,
            finishedCount == 0 ? 0 : completedCount * 100.0 / finishedCount,
            traveledMeters / 1000,
            averageCompletionSeconds,
            favoriteTags);
    }

    // A tour completed twice brings its tags twice. Among tags found equally often, the alphabetical order decides.
    private static Task<List<string>> FavoriteTagsAsync(ExplorationDbContext dbContext, IQueryable<TourSession> completed)
    {
        return completed
            .Join(dbContext.Tours, session => session.TourId, tour => tour.Id, (session, tour) => tour)
            .SelectMany(tour => tour.Tags)
            .GroupBy(tag => tag)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Take(FavoriteTagCount)
            .Select(group => group.Key)
            .ToListAsync();
    }
}
