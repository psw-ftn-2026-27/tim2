using Games.Application.TraitorGames;
using Games.Domain.Locations;
using Games.Domain.TraitorGames;
using Identity.Contracts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TraitorGamePlaying;

// The query shows the game as stored; an ended task phase or voting is closed only by a command.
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
        var names = await TraitorPlayerNames.GetAsync(_identityApi, players);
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
                    task.QuizId, quiz?.Name, quiz?.Location, task.Answer?.IsCorrect, TraitorPointRange.MetersToRange(playerLocation, quiz?.Location));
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
