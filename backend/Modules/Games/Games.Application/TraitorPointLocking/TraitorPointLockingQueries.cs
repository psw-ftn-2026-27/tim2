using Games.Application.QuizLocations;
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

        var quizIds = game.Points().ToList();
        var quizzes = await _gameReadRepository.GetTaskQuizzesAsync(quizIds);
        var position = await _positionsApi.GetPositionAsync(playerId);
        var playerLocation = position is null ? null : new Location(position.Latitude, position.Longitude);
        var points = quizIds
            .Select(quizId =>
            {
                var quiz = quizzes.FirstOrDefault(quiz => quiz.QuizId == quizId);
                var pendingOrActiveLock = game.Locks().PendingOrActiveLock(quizId, now);
                var refusal = game.Locks().LockRefusalReason(quizId, now);
                return new TraitorLockPointDto(
                    quizId,
                    quiz?.Name,
                    quiz?.Location,
                    MetersToRange(playerLocation, quiz?.Location),
                    pendingOrActiveLock?.StartsAt,
                    pendingOrActiveLock?.EndsAt,
                    game.Locks().ActiveLock(quizId, now) is not null,
                    refusal is null ? null : TraitorLockRefusalMessage.For(refusal.Value));
            })
            .OrderBy(point => point.Name)
            .ToList();
        return new TraitorLockOptionsDto(game.Locks().RemainingLocks(), points);
    }

    // How much closer the traitor must come to the point, rounded up so that 0 means within its range; the same
    // calculation as for the tasks in TraitorGamePlayingQueries.
    private static int? MetersToRange(Location? playerLocation, QuizLocationDto? quizLocation)
    {
        if (playerLocation is null || quizLocation is null)
        {
            return null;
        }

        var distance = playerLocation.DistanceInMetersTo(new Location(quizLocation.Latitude, quizLocation.Longitude));
        return (int)Math.Ceiling(Math.Max(0, distance - quizLocation.RangeInMeters));
    }
}
