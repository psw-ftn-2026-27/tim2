using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGameVoting;

// The reveal uses the aggregate, because the domain decides who won; it changes nothing.
public sealed class TraitorGameVotingQueries
{
    private readonly ITraitorGameRepository _gameRepository;

    public TraitorGameVotingQueries(ITraitorGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    // A game that does not exist and a game the player is not in get the same answer.
    public async Task<TraitorRevealDto> GetRevealAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null || !game.HasAccepted(playerId))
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
            votes);
    }
}
