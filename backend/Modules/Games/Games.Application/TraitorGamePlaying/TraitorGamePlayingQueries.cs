using Games.Application.QuizLocations;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Identity.Contracts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGamePlaying;

// The queries show the offer and the game as stored; an ended offer is closed only by a command.
public sealed class TraitorGamePlayingQueries
{
    private readonly ITraitorGameReadRepository _gameReadRepository;
    private readonly ITraitorGameRepository _gameRepository;
    private readonly IIdentityApi _identityApi;
    private readonly IPositionsApi _positionsApi;

    public TraitorGamePlayingQueries(
        ITraitorGameReadRepository gameReadRepository,
        ITraitorGameRepository gameRepository,
        IIdentityApi identityApi,
        IPositionsApi positionsApi)
    {
        _gameReadRepository = gameReadRepository;
        _gameRepository = gameRepository;
        _identityApi = identityApi;
        _positionsApi = positionsApi;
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
        var position = await _positionsApi.GetPositionAsync(playerId);
        var playerLocation = position is null ? null : new Location(position.Latitude, position.Longitude);
        var tasks = game.Tasks.Select(task => task with { MetersToRange = MetersToRange(playerLocation, task.Location) }).ToList();
        // Whether the task phase lasts is the game's own rule, so the game answers it.
        var isInTaskPhase = (await _gameRepository.GetByIdAsync(gameId))!.IsInTaskPhase(DateTime.UtcNow);
        return new TraitorGameDto(game.GameId, game.IsTraitor, tasks, AcceptedNames(game.Players, names), game.TasksEndAt, isInTaskPhase);
    }

    // How much closer the player must come to the quiz of a task, rounded up so that 0 means within its range.
    private static int? MetersToRange(Location? playerLocation, QuizLocationDto? quizLocation)
    {
        if (playerLocation is null || quizLocation is null)
        {
            return null;
        }

        var distance = playerLocation.DistanceInMetersTo(new Location(quizLocation.Latitude, quizLocation.Longitude));
        return (int)Math.Ceiling(Math.Max(0, distance - quizLocation.RangeInMeters));
    }

    // All players of the offer come from Identity in one call, which allows at most 100 IDs. An offer holds everyone
    // in the solved run, which may be a few more than its social challenge requires (at most 100), so an offer that
    // large is not expected. Identity returns the players in no particular order and leaves out a player who is no
    // longer an explorer, so they are matched by ID and such a player gets no email.
    private async Task<Dictionary<Guid, string>> GetNamesAsync(List<TraitorGamePlayerDto> players)
    {
        var playerIds = players.Select(player => player.PlayerId).ToList();
        var explorers = await _identityApi.GetExplorersByIdsAsync(playerIds);
        var emailsById = explorers.ToDictionary(explorer => explorer.UserId, explorer => explorer.Email);
        var emails = playerIds.ToDictionary(playerId => playerId, playerId => emailsById.GetValueOrDefault(playerId));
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
