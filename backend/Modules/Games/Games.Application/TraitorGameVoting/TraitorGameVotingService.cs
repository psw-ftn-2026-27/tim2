using Games.Application.Quizzes;
using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGameVoting;

// Every command may be the one that starts or finishes the voting; the game changes nothing when it is not time yet,
// and then nothing is written. When the traitor is gone, only the cancellation of the game is saved. Nothing is
// returned: the page reloads the game.
public sealed class TraitorGameVotingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly TraitorPointLocker _pointLocker;
    private readonly IPositionsApi _positionsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorGameVotingService(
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

    public async Task CastVoteAsync(Guid gameId, Guid playerId, CastTraitorVoteDto dto)
    {
        var game = await GetGameAsync(gameId);
        var now = DateTime.UtcNow;

        game.EnsureIsPlaying(playerId);
        if (!game.CancelIfTraitorGone(now))
        {
            game.StartVotingIfDue(now);
            game.CastVote(playerId, dto.VotedForPlayerId, now);
            game.FinishVotingIfDue(now);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckVotingAsync(Guid gameId, Guid playerId)
    {
        var game = await GetGameAsync(gameId);
        var now = DateTime.UtcNow;

        game.EnsureIsPlaying(playerId);
        if (!game.CancelIfTraitorGone(now))
        {
            game.RecordPresence(playerId, now);
            await RecordLockStartsAsync(game, now);
            game.StartVotingIfDue(now);
            game.FinishVotingIfDue(now);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // No request comes at the moment a lock starts, so the first check after it records who was in range. Without the quiz
    // of the point its range is not known, so nothing is recorded.
    private async Task RecordLockStartsAsync(TraitorGame game, DateTime now)
    {
        var quizIds = game.PointsAwaitingStartRecord(now);
        if (quizIds.Count == 0)
        {
            return;
        }

        var positions = await TraitorPlayerPositions.GetAsync(_positionsApi, game);
        foreach (var quizId in quizIds)
        {
            var quiz = await _quizRepository.GetByIdAsync(quizId);
            if (quiz is not null)
            {
                _pointLocker.RecordStart(game, quiz, positions, now);
            }
        }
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
}
