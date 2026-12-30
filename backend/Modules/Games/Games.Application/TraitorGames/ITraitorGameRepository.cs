using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGames;

public interface ITraitorGameRepository
{
    Task<TraitorGame?> GetByIdAsync(Guid id);
    Task<List<TraitorGame>> GetUnfinishedAcceptedByPlayerAsync(Guid playerId, Guid excludedGameId);
    Task<List<TraitorGame>> GetAllFinishedAsync();
    void Add(TraitorGame game);
}
