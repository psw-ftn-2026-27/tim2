using Games.Domain.TreasureHuntAttempts;

namespace Games.Application.TreasureHuntAttempts;

public interface ITreasureHuntAttemptRepository
{
    Task<List<TreasureHuntAttempt>> GetAllByTreasureHuntAndPlayerAsync(Guid treasureHuntId, Guid playerId);
    // Stored as in progress, so an attempt whose deadline passed is returned too and rejects the command itself.
    Task<TreasureHuntAttempt?> GetInProgressAsync(Guid treasureHuntId, Guid playerId);
    Task<TreasureHuntAttempt?> GetLatestAsync(Guid treasureHuntId, Guid playerId);
    Task<List<TreasureHuntAttempt>> GetAllInProgressByTreasureHuntAsync(Guid treasureHuntId);
    Task<List<TreasureHuntAttempt>> GetAllByTreasureHuntAsync(Guid treasureHuntId);
    Task<List<TreasureHuntAttempt>> GetCompletedByPlayerSinceAsync(Guid playerId, DateTime since);
    void Add(TreasureHuntAttempt attempt);
}
