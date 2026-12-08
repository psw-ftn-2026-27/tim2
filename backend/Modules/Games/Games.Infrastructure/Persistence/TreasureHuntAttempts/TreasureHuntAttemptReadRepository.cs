using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHuntLeaderboard;
using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

// The durations are computed, sorted and aggregated in the database, so no attempt is loaded into memory.
internal sealed class TreasureHuntAttemptReadRepository : ITreasureHuntAttemptReadRepository
{
    private readonly GamesDbContext _dbContext;

    public TreasureHuntAttemptReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<TreasureHuntStatisticsDto> GetStatisticsAsync(Guid treasureHuntId, DateTime now)
    {
        var row = await _dbContext.TreasureHuntAttempts
            .AsNoTracking()
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId)
            .GroupBy(attempt => attempt.TreasureHuntId)
            .Select(attempts => new StatisticsRow
            {
                StartedCount = attempts.Count(),
                CompletedCount = attempts.Count(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed),
                AbandonedCount = attempts.Count(attempt =>
                    attempt.Status == TreasureHuntAttemptStatus.Abandoned
                    || (attempt.Status == TreasureHuntAttemptStatus.InProgress && attempt.DeadlineAt <= now)),
                FastestDurationInSeconds = attempts
                    .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed)
                    .Min(attempt => (double?)(attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds),
                AverageDurationInSeconds = attempts
                    .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed)
                    .Average(attempt => (double?)(attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds)
            })
            .FirstOrDefaultAsync();

        // A treasure hunt without attempts has no group, so its counts are zero and nothing is divided by zero.
        if (row is null)
        {
            return new TreasureHuntStatisticsDto(0, 0, 0, null, null, null);
        }
        return new TreasureHuntStatisticsDto(
            row.StartedCount,
            row.CompletedCount,
            row.AbandonedCount,
            (int)Math.Round(row.CompletedCount * 100.0 / row.StartedCount),
            row.FastestDurationInSeconds is null ? null : (int)Math.Round(row.FastestDurationInSeconds.Value),
            row.AverageDurationInSeconds is null ? null : (int)Math.Round(row.AverageDurationInSeconds.Value));
    }

    public async Task<PageResult<CompletedAttemptDto>> GetCompletedAsync(Guid treasureHuntId, int page, int pageSize)
    {
        var completedAttempts = _dbContext.TreasureHuntAttempts
            .AsNoTracking()
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId && attempt.Status == TreasureHuntAttemptStatus.Completed)
            .OrderBy(attempt => attempt.CompletedAt!.Value - attempt.StartedAt)
            .ThenBy(attempt => attempt.CompletedAt)
            .ThenBy(attempt => attempt.Id);

        var totalCount = await completedAttempts.CountAsync();
        var rows = await completedAttempts
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(attempt => new CompletedAttemptRow
            {
                PlayerId = attempt.PlayerId,
                DurationInSeconds = (attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds,
                CompletedAt = attempt.CompletedAt!.Value
            })
            .ToListAsync();

        var items = rows.Select(ToDto).ToList();
        return new PageResult<CompletedAttemptDto>(items, totalCount);
    }

    private static CompletedAttemptDto ToDto(CompletedAttemptRow row)
    {
        return new CompletedAttemptDto(row.PlayerId, (int)Math.Round(row.DurationInSeconds), row.CompletedAt);
    }

    private sealed class StatisticsRow
    {
        public int StartedCount { get; init; }
        public int CompletedCount { get; init; }
        public int AbandonedCount { get; init; }
        public double? FastestDurationInSeconds { get; init; }
        public double? AverageDurationInSeconds { get; init; }
    }

    private sealed class CompletedAttemptRow
    {
        public Guid PlayerId { get; init; }
        public double DurationInSeconds { get; init; }
        public DateTime CompletedAt { get; init; }
    }
}
