using Games.Application.Quizzes;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorPointLocking;

// The player and the positions come from the login and from Positions; the client sends only the game and the quiz
// of the point. When the traitor is gone, only the cancellation of the game is saved. Nothing is returned: the page
// reloads the game and the points it can lock.
public sealed class TraitorPointLockingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorPointLocker _pointLocker;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorPointLockingService(
        ITraitorGameRepository gameRepository,
        IQuizRepository quizRepository,
        TraitorPointLocker pointLocker,
        IPositionsApi positionsApi,
        IUnitOfWork unitOfWork)
    {
        _gameRepository = gameRepository;
        _quizRepository = quizRepository;
        _pointLocker = pointLocker;
        _positionsApi = positionsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task LockPointAsync(Guid gameId, Guid quizId, Guid playerId)
    {
        var game = await GetGameAsync(gameId);
        var now = DateTime.UtcNow;

        game.EnsureIsPlaying(playerId);
        if (!game.CancelIfTraitorGone(now))
        {
            await EnsureHasPositionAsync(playerId);
            var quiz = await GetQuizAsync(quizId);
            var positions = await GetPositionsAsync(game);
            _pointLocker.Lock(game, quiz, positions, playerId, now);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task EnsureHasPositionAsync(Guid playerId)
    {
        var position = await _positionsApi.GetPositionAsync(playerId);
        if (position is null)
        {
            throw new NotFoundException("Your position is not set. Click on the map to set it.");
        }
    }

    // Positions returns one user at a time. A game has few players and the traitor at most a few locks, so they are
    // asked one after another.
    private async Task<Dictionary<Guid, Location?>> GetPositionsAsync(TraitorGame game)
    {
        var positions = new Dictionary<Guid, Location?>();
        foreach (var player in game.Players)
        {
            var position = await _positionsApi.GetPositionAsync(player.PlayerId);
            positions[player.PlayerId] = position is null ? null : new Location(position.Latitude, position.Longitude);
        }
        return positions;
    }

    private async Task<TraitorGame> GetGameAsync(Guid gameId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null)
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }
        return game;
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException("The quiz of this point no longer exists, so the point cannot be locked.");
        }
        return quiz;
    }
}
