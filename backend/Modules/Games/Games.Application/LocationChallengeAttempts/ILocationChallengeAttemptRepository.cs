using Games.Domain.LocationChallengeAttempts;

namespace Games.Application.LocationChallengeAttempts;

public interface ILocationChallengeAttemptRepository
{
    Task<LocationChallengeAttempt?> GetByChallengePlayerAndRoundAsync(Guid challengeId, Guid playerId, int round);
    Task<List<LocationChallengeAttempt>> GetAllByChallengeAsync(Guid challengeId);
    Task<List<LocationChallengeAttempt>> GetSolvedByPlayerSinceAsync(Guid playerId, DateTime since);
    void Add(LocationChallengeAttempt attempt);
    void RemoveRange(List<LocationChallengeAttempt> attempts);
}
