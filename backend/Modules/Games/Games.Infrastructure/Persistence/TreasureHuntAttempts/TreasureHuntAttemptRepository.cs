using Games.Application.TreasureHuntAttempts;
using Games.Domain.TreasureHuntAttempts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.TreasureHuntAttempts;

internal sealed class TreasureHuntAttemptRepository : ITreasureHuntAttemptRepository
{
    private readonly GamesDbContext _dbContext;

    public TreasureHuntAttemptRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<TreasureHuntAttempt>> GetAllByTreasureHuntAndPlayerAsync(Guid treasureHuntId, Guid playerId)
    {
        return _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId && attempt.PlayerId == playerId)
            .ToListAsync();
    }

    public Task<TreasureHuntAttempt?> GetInProgressAsync(Guid treasureHuntId, Guid playerId)
    {
        return _dbContext.TreasureHuntAttempts.FirstOrDefaultAsync(attempt =>
            attempt.TreasureHuntId == treasureHuntId
            && attempt.PlayerId == playerId
            && attempt.Status == TreasureHuntAttemptStatus.InProgress);
    }

    public Task<TreasureHuntAttempt?> GetLatestAsync(Guid treasureHuntId, Guid playerId)
    {
        return _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId && attempt.PlayerId == playerId)
            .OrderByDescending(attempt => attempt.StartedAt)
            .FirstOrDefaultAsync();
    }

    public Task<List<TreasureHuntAttempt>> GetAllInProgressByTreasureHuntAsync(Guid treasureHuntId)
    {
        return _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId && attempt.Status == TreasureHuntAttemptStatus.InProgress)
            .ToListAsync();
    }

    public Task<List<TreasureHuntAttempt>> GetAllByTreasureHuntAsync(Guid treasureHuntId)
    {
        return _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.TreasureHuntId == treasureHuntId)
            .ToListAsync();
    }

    public Task<List<TreasureHuntAttempt>> GetCompletedByPlayerSinceAsync(Guid playerId, DateTime since)
    {
        return _dbContext.TreasureHuntAttempts
            .Where(attempt => attempt.PlayerId == playerId
                && attempt.Status == TreasureHuntAttemptStatus.Completed
                && attempt.CompletedAt >= since)
            .ToListAsync();
    }

    public void Add(TreasureHuntAttempt attempt)
    {
        _dbContext.TreasureHuntAttempts.Add(attempt);
    }
}
