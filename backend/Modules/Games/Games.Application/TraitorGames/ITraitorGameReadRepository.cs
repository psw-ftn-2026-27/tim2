using Games.Application.TraitorGameOffering;
using Games.Application.TraitorGamePlaying;

namespace Games.Application.TraitorGames;

public interface ITraitorGameReadRepository
{
    Task<TraitorOfferStateDto?> GetLatestOfferAsync(Guid challengeId, Guid playerId);
    Task<List<TraitorTaskQuizDto>> GetTaskQuizzesAsync(List<Guid> quizIds);
}
