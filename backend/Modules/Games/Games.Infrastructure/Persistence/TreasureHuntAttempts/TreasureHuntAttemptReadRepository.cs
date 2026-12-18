using System.Linq.Expressions;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHuntLeaderboard;
using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

// The counts, the sorting and the fastest and average durations are computed in the database, so no attempt is
// loaded into memory; only the rows of one page are read.
internal sealed class TreasureHuntAttemptReadRepository : ITreasureHuntAttemptReadRepository
{
    // Written once as an expression, so the database sorts and aggregates by the same duration.
    private static readonly Expression<Func<TreasureHuntAttempt, double>> DurationInSeconds =
        attempt => (attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds;

    private readonly GamesDbContext _dbContext;

    public TreasureHuntAttemptReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<TreasureHuntStatisticsDto> GetStatisticsAsync(Guid treasureHuntId, DateTime now)
    {
        var counts = await GetCountsAsync(treasureHuntId, now);
        // A treasure hunt without attempts has no group, so its counts are zero and nothing is divided by zero.
        if (counts is null)
        {
            return new TreasureHuntStatisticsDto(0, 0, 0, null, null, null);
        }
        var durations = CompletedAttempts(treasureHuntId).Select(DurationInSeconds);
        var fastest = await durations.MinAsync(duration => (double?)duration);
        var average = await durations.AverageAsync(duration => (double?)duration);
        return ToStatisticsDto(counts, fastest, average);
    }

    public async Task<PageResult<CompletedAttemptDto>> GetCompletedAsync(Guid treasureHuntId, int page, int pageSize)
    {
        var completedAttempts = CompletedAttempts(treasureHuntId)
            .OrderBy(DurationInSeconds)
            .ThenBy(attempt => attempt.CompletedAt)
            .ThenBy(attempt => attempt.Id);

        var totalCount = await completedAttempts.CountAsync();
        var rows = await completedAttempts
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(attempt => new CompletedAttemptRow
            {
                PlayerId = attempt.PlayerId,
                StartedAt = attempt.StartedAt,
                CompletedAt = attempt.CompletedAt!.Value
            })
            .ToListAsync();

        return new PageResult<CompletedAttemptDto>(rows.Select(ToCompletedAttemptDto).ToList(), totalCount);
    }

    private IQueryable<TreasureHuntAttempt> CompletedAttempts(Guid treasureHuntId)
    {
        return _dbContext.TreasureHuntAttempts
            .AsNoTracking()
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId && attempt.Status == TreasureHuntAttemptStatus.Completed);
    }

    // An attempt stored as in progress whose deadline passed before now counts as abandoned.
    private Task<CountsRow?> GetCountsAsync(Guid treasureHuntId, DateTime now)
    {
        return _dbContext.TreasureHuntAttempts
            .AsNoTracking()
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId)
            .GroupBy(attempt => attempt.TreasureHuntId)
            .Select(attempts => new CountsRow
            {
                StartedCount = attempts.Count(),
                CompletedCount = attempts.Count(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed),
                AbandonedCount = attempts.Count(attempt =>
                    attempt.Status == TreasureHuntAttemptStatus.Abandoned
                    || (attempt.Status == TreasureHuntAttemptStatus.InProgress && attempt.DeadlineAt <= now))
            })
            .FirstOrDefaultAsync();
    }

    private static TreasureHuntStatisticsDto ToStatisticsDto(CountsRow counts, double? fastest, double? average)
    {
        return new TreasureHuntStatisticsDto(
            counts.StartedCount,
            counts.CompletedCount,
            counts.AbandonedCount,
            (int)Math.Round(counts.CompletedCount * 100.0 / counts.StartedCount),
            fastest is null ? null : (int)Math.Round(fastest.Value),
            average is null ? null : (int)Math.Round(average.Value));
    }

    private static CompletedAttemptDto ToCompletedAttemptDto(CompletedAttemptRow row)
    {
        var durationInSeconds = (int)Math.Round((row.CompletedAt - row.StartedAt).TotalSeconds);
        return new CompletedAttemptDto(row.PlayerId, durationInSeconds, row.CompletedAt);
    }

    private sealed class CountsRow
    {
        public int StartedCount { get; init; }
        public int CompletedCount { get; init; }
        public int AbandonedCount { get; init; }
    }

    private sealed class CompletedAttemptRow
    {
        public Guid PlayerId { get; init; }
        public DateTime StartedAt { get; init; }
        public DateTime CompletedAt { get; init; }
    }
}
