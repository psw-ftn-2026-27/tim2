using Games.Application.QuizLocations;
using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Identity.Contracts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGamePlaying;

// The queries show the offer and the game as stored; an ended offer, task phase or voting is closed only by a command.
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
        var acceptedPlayers = AcceptedPlayers(offer.Players, names).Select(player => player.Name).ToList();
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

    // A game that does not exist, one that has not started and one the player is not in get the same answer.
    // Everything about the game comes from the one loaded game, so its parts always agree; its own rules decide the
    // phase and the end of the voting. Only the role and the tasks of the player who asks are taken from it.
    public async Task<TraitorGameDto> GetGameAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null || game.TasksEndAt is null || !game.HasAccepted(playerId))
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }

        var now = DateTime.UtcNow;
        var players = game.Players.Select(player => new TraitorGamePlayerDto(player.PlayerId, player.Response)).ToList();
        var names = await GetNamesAsync(players);
        return new TraitorGameDto(
            game.Id,
            game.TraitorId == playerId,
            await GetTasksAsync(game, playerId),
            AcceptedPlayers(players, names),
            game.TasksEndAt.Value,
            game.IsInTaskPhase(now),
            game.Status,
            VotingFor(game, playerId),
            await GetStartedLocksAsync(game, now));
    }

    // The same for every player, the traitor too.
    private async Task<List<TraitorStartedLockDto>> GetStartedLocksAsync(TraitorGame game, DateTime now)
    {
        var startedLocks = game.Locks().StartedLocks(now);
        var quizzes = await _gameReadRepository.GetTaskQuizzesAsync(startedLocks.Select(pointLock => pointLock.QuizId).ToList());
        return startedLocks
            .OrderBy(pointLock => pointLock.StartsAt)
            .Select(pointLock =>
            {
                var quiz = quizzes.FirstOrDefault(quiz => quiz.QuizId == pointLock.QuizId);
                return new TraitorStartedLockDto(
                    pointLock.QuizId,
                    quiz?.Name,
                    quiz?.Location,
                    pointLock.StartsAt,
                    pointLock.EndsAt,
                    game.Locks().ActiveLock(pointLock.QuizId, now) is not null);
            })
            .ToList();
    }

    private async Task<List<TraitorTaskDto>> GetTasksAsync(TraitorGame game, Guid playerId)
    {
        var tasks = game.Players.Single(player => player.PlayerId == playerId).Tasks;
        var quizzes = await _gameReadRepository.GetTaskQuizzesAsync(tasks.Select(task => task.QuizId).ToList());
        var position = await _positionsApi.GetPositionAsync(playerId);
        var playerLocation = position is null ? null : new Location(position.Latitude, position.Longitude);
        // The database returns the tasks in no particular order, and the page numbers them, so they are ordered here.
        return tasks
            .OrderBy(task => task.Id)
            .Select(task =>
            {
                var quiz = quizzes.FirstOrDefault(quiz => quiz.QuizId == task.QuizId);
                return new TraitorTaskDto(
                    task.QuizId, quiz?.Name, quiz?.Location, task.Answer?.IsCorrect, MetersToRange(playerLocation, quiz?.Location));
            })
            .ToList();
    }

    private static TraitorVotingDto? VotingFor(TraitorGame game, Guid playerId)
    {
        if (game.Status != TraitorGameStatus.Voting)
        {
            return null;
        }

        return new TraitorVotingDto(
            game.VotingEndsAt()!.Value,
            game.Players.Count(player => player.Vote is not null),
            game.Players.Count(player => player.Response == TraitorGameResponse.Accepted),
            game.Players.Single(player => player.PlayerId == playerId).Vote?.VotedForPlayerId);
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

    // Ordered by name, so the order says nothing about the roles.
    private static List<TraitorPlayerDto> AcceptedPlayers(List<TraitorGamePlayerDto> players, Dictionary<Guid, string> names)
    {
        return players
            .Where(player => player.Response == TraitorGameResponse.Accepted)
            .Select(player => new TraitorPlayerDto(player.PlayerId, names[player.PlayerId]))
            .OrderBy(player => player.Name)
            .ToList();
    }
}
