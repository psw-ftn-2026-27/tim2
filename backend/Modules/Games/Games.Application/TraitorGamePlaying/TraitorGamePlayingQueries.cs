using Games.Application.TraitorGames;
using Games.Domain.TraitorGames;
using Identity.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGamePlaying;

// The queries show the offer and the game as stored; an ended offer is closed only by a command.
public sealed class TraitorGamePlayingQueries
{
    private readonly ITraitorGameReadRepository _gameReadRepository;
    private readonly IIdentityApi _identityApi;

    public TraitorGamePlayingQueries(ITraitorGameReadRepository gameReadRepository, IIdentityApi identityApi)
    {
        _gameReadRepository = gameReadRepository;
        _identityApi = identityApi;
    }

    // Returns nothing when the player has no offer on the challenge or declined the latest one.
    public async Task<TraitorOfferDto?> GetOfferAsync(Guid challengeId, Guid playerId)
    {
        var offer = await _gameReadRepository.GetLatestOfferAsync(challengeId, playerId);
        var response = offer?.Players.Single(player => player.PlayerId == playerId).Response;
        if (offer is null || response == TraitorGameResponse.Declined)
        {
            return null;
        }

        var names = await GetNamesAsync(offer.Players);
        var acceptedPlayers = AcceptedNames(offer.Players, names);
        return new TraitorOfferDto(
            offer.GameId,
            offer.Status,
            response!.Value,
            offer.OfferEndsAt,
            (int)offer.GameDuration.TotalMinutes,
            acceptedPlayers,
            Math.Max(0, TraitorGame.MinimumPlayers - acceptedPlayers.Count),
            offer.FailureReason);
    }

    // A game that does not exist and a game the player is not in get the same answer.
    public async Task<TraitorGameDto> GetGameAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameReadRepository.GetGameAsync(gameId, playerId);
        if (game is null)
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }

        var names = await GetNamesAsync(game.Players);
        return new TraitorGameDto(game.GameId, game.IsTraitor, game.Tasks, AcceptedNames(game.Players, names), game.TasksEndAt);
    }

    // Identity offers one explorer per call, so each player of the offer costs one call.
    private async Task<Dictionary<Guid, string>> GetNamesAsync(List<TraitorGamePlayerDto> players)
    {
        var emails = new Dictionary<Guid, string?>();
        foreach (var player in players)
        {
            var explorer = await _identityApi.GetExplorerAsync(player.PlayerId);
            emails[player.PlayerId] = explorer?.Email;
        }
        return TraitorPlayerNames.FromEmails(emails);
    }

    private static List<string> AcceptedNames(List<TraitorGamePlayerDto> players, Dictionary<Guid, string> names)
    {
        return players
            .Where(player => player.Response == TraitorGameResponse.Accepted)
            .Select(player => names[player.PlayerId])
            .Order()
            .ToList();
    }
}
