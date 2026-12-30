using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGameVoting;

// Every command may be the one that starts or finishes the voting; the game changes nothing when it is not time yet,
// and then nothing is written. When the traitor is gone, only the cancellation of the game is saved. Nothing is
// returned: the page reloads the game.
public sealed class TraitorGameVotingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorGameVotingService(ITraitorGameRepository gameRepository, IUnitOfWork unitOfWork)
    {
        _gameRepository = gameRepository;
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
            game.StartVotingIfDue(now);
            game.FinishVotingIfDue(now);
        }
        await _unitOfWork.SaveChangesAsync();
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
