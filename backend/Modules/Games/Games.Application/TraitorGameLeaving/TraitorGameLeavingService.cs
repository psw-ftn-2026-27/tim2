using Games.Application.TraitorGames;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGameLeaving;

// Nothing is returned: the page moves to the social challenge, whose offer tells what became of the game.
public sealed class TraitorGameLeavingService
{
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TraitorGameLeavingService(ITraitorGameRepository gameRepository, IUnitOfWork unitOfWork)
    {
        _gameRepository = gameRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task LeaveAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null)
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }
        var now = DateTime.UtcNow;

        // The leaving may be what the others were waiting for, so the start and the end of the voting are checked after it.
        game.EnsureIsPlaying(playerId);
        if (!game.CancelIfTraitorGone(now))
        {
            game.StartVotingIfDue(now);
            game.Leave(playerId, now);
            game.StartVotingIfDue(now);
            game.FinishVotingIfDue(now);
        }
        await _unitOfWork.SaveChangesAsync();
    }
}
