using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGames;

public interface ITraitorGameRepository
{
    Task<TraitorGame?> GetByIdAsync(Guid id);
    Task<List<TraitorGame>> GetUnfinishedAcceptedByPlayerAsync(Guid playerId, Guid excludedGameId);
    Task<List<TraitorGame>> GetAllFinishedAndCancelledAsync();
    void Add(TraitorGame game);
}
