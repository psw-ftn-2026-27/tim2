using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGameVoting;

// The reveal uses the aggregate, because the domain decides who won; it changes nothing.
public sealed class TraitorGameVotingQueries
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly ITraitorGameReadRepository _gameReadRepository;

    public TraitorGameVotingQueries(ITraitorGameRepository gameRepository, ITraitorGameReadRepository gameReadRepository)
    {
        _gameRepository = gameRepository;
        _gameReadRepository = gameReadRepository;
    }

    // A game that does not exist and a game the player is not in, or has left, get the same answer.
    public async Task<TraitorRevealDto> GetRevealAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null || !game.IsPlaying(playerId))
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }
        var outcome = game.Outcome();
        if (outcome is null)
        {
            throw new DomainException("This Traitor game is not finished yet.");
        }

        var votes = game.Players
            .Where(player => player.Response == TraitorGameResponse.Accepted)
            .Select(player => new TraitorRevealedVoteDto(player.PlayerId, player.Vote?.VotedForPlayerId))
            .ToList();
        return new TraitorRevealDto(
            outcome.Winner(),
            game.TraitorId!.Value,
            outcome.IsTraitorFound(),
            outcome.SolvedTeamTaskCount(),
            outcome.TeamTaskCount(),
            votes,
            await GetRevealedLocksAsync(game));
    }

    private async Task<List<TraitorRevealedLockDto>> GetRevealedLocksAsync(TraitorGame game)
    {
        var startedLocks = game.Locks().StartedLocks(DateTime.UtcNow);
        var quizzes = await _gameReadRepository.GetTaskQuizzesAsync(startedLocks.Select(pointLock => pointLock.QuizId).ToList());
        return startedLocks
            .OrderBy(pointLock => pointLock.StartsAt)
            .Select(pointLock => new TraitorRevealedLockDto(
                quizzes.FirstOrDefault(quiz => quiz.QuizId == pointLock.QuizId)?.Name,
                pointLock.StartsAt,
                pointLock.PlayersInRangeIds,
                pointLock.PlayersInRangeAtStartIds))
            .ToList();
    }
}
