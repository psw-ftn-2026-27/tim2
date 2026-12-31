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
    // phase and the end of the voting. Only the role and the tasks of the player who asks are taken from it. A cancelled
    // game goes before a player who left, so everyone in it sees that it was cancelled.
    public async Task<TraitorGameDto> GetGameAsync(Guid gameId, Guid playerId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null || game.TasksEndAt is null || !game.HasAccepted(playerId))
        {
            throw new NotFoundException($"Traitor game {gameId} does not exist.");
        }

        var state = new TraitorGameDto
        {
            GameId = game.Id,
            ChallengeId = game.ChallengeId,
            Status = game.Status,
            HasLeft = !game.IsPlaying(playerId)
        };
        if (game.Status == TraitorGameStatus.Cancelled)
        {
            var names = await GetNamesAsync(game);
            return state with { TraitorName = names[game.TraitorId!.Value] };
        }
        return state.HasLeft ? state : await WithPlayAsync(state, game, playerId);
    }

    // Only for a player who is still in the game.
    private async Task<TraitorGameDto> WithPlayAsync(TraitorGameDto state, TraitorGame game, Guid playerId)
    {
        var now = DateTime.UtcNow;
        return state with
        {
            IsTraitor = game.TraitorId == playerId,
            Tasks = await GetTasksAsync(game, playerId),
            Players = AcceptedPlayers(game, await GetNamesAsync(game)),
            TasksEndAt = game.TasksEndAt,
            IsInTaskPhase = game.IsInTaskPhase(now),
            TraitorAbsenceLimitInMinutes = (int)game.Settings.TraitorAbsenceLimit.TotalMinutes,
            Voting = VotingFor(game, playerId),
            StartedLocks = await GetStartedLocksAsync(game, now)
        };
    }

    private Task<Dictionary<Guid, string>> GetNamesAsync(TraitorGame game)
    {
        var players = game.Players
            .Select(player => new TraitorGamePlayerDto(player.PlayerId, player.Response, player.LeftAt is not null))
            .ToList();
        return TraitorPlayerNames.GetAsync(_identityApi, players);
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
            game.Players.Count(player => game.IsPlaying(player.PlayerId)),
            game.Players.Single(player => player.PlayerId == playerId).Vote?.VotedForPlayerId);
    }

    // Ordered by name, so the order says nothing about the roles.
    private static List<TraitorPlayerDto> AcceptedPlayers(TraitorGame game, Dictionary<Guid, string> names)
    {
        return game.Players
            .Where(player => player.Response == TraitorGameResponse.Accepted)
            .Select(player => new TraitorPlayerDto(player.PlayerId, names[player.PlayerId], player.LeftAt is not null))
            .OrderBy(player => player.Name)
            .ToList();
    }
}
