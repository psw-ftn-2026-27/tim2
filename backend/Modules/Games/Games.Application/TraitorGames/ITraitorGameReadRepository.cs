using Games.Application.TraitorGamePlaying;

namespace Games.Application.TraitorGames;

public interface ITraitorGameReadRepository
{
    Task<TraitorOfferStateDto?> GetLatestOfferAsync(Guid challengeId, Guid playerId);
    Task<TraitorGameStateDto?> GetGameAsync(Guid gameId, Guid playerId);
}
