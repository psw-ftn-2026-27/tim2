using Games.Application.TraitorGamePlaying;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorPointLocking;

// The points the traitor can lock use the aggregate, because the game decides why a point cannot be locked now.
// It changes nothing.
public sealed class TraitorPointLockingQueries
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly ITraitorGameReadRepository _gameReadRepository;
    private readonly IPositionsApi _positionsApi;

    public TraitorPointLockingQueries(
        ITraitorGameRepository gameRepository,
        ITraitorGameReadRepository gameReadRepository,
        IPositionsApi positionsApi)
    {
        _gameRepository = gameRepository;
        _gameReadRepository = gameReadRepository;
        _positionsApi = positionsApi;
    }

    // Only for the traitor and only in the task phase. A game that does not exist and a game the player is not in get
    // the same answer. Neither whose tasks the points are nor who was in range is returned.
    public async Task<TraitorLockOptionsDto> GetLockOptionsAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null || !game.HasAccepted(playerId))
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }
        var now = DateTime.UtcNow;
        game.EnsureCanLock(playerId, now);

        var locks = game.Locks();
        var quizIds = game.Points().ToList();
        var quizzes = await _gameReadRepository.GetTaskQuizzesAsync(quizIds);
        var position = await _positionsApi.GetPositionAsync(playerId);
        var playerLocation = position is null ? null : new Location(position.Latitude, position.Longitude);
        var points = quizIds
            .Select(quizId => ToPoint(quizId, quizzes.FirstOrDefault(quiz => quiz.QuizId == quizId), locks, playerLocation, now))
            .OrderBy(point => point.Name)
            .ToList();
        return new TraitorLockOptionsDto(locks.RemainingLocks(), points);
    }

    private static TraitorLockPointDto ToPoint(
        Guid quizId, TraitorTaskQuizDto? quiz, TraitorGameLocks locks, Location? playerLocation, DateTime now)
    {
        var pendingOrActiveLock = locks.PendingOrActiveLock(quizId, now);
        var refusal = locks.LockRefusalReason(quizId, now);
        return new TraitorLockPointDto(
            quizId,
            quiz?.Name,
            quiz?.Location,
            TraitorPointRange.MetersToRange(playerLocation, quiz?.Location),
            pendingOrActiveLock?.StartsAt,
            pendingOrActiveLock?.EndsAt,
            locks.ActiveLock(quizId, now) is not null,
            refusal is null ? null : TraitorLockRefusalMessage.For(refusal.Value));
    }
}
