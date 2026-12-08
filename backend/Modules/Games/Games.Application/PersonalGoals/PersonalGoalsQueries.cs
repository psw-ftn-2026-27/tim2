using Games.Application.LocationChallengeAttempts;
using Games.Application.QuizAttempts;
using Games.Application.SocialChallengeRuns;
using Games.Application.TreasureHuntAttempts;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

// The progress and the state are derived by the goal itself, so the aggregates are loaded and nothing is saved.
// A player has few goals, so loading all of them does not need paging.
public sealed class PersonalGoalsQueries
{
    private readonly IPersonalGoalRepository _goalRepository;
    private readonly IQuizAttemptRepository _quizAttemptRepository;
    private readonly ILocationChallengeAttemptRepository _locationChallengeAttemptRepository;
    private readonly ISocialChallengeRunRepository _socialChallengeRunRepository;
    private readonly ITreasureHuntAttemptRepository _treasureHuntAttemptRepository;
    private readonly XpGainCollector _gainCollector;
    private readonly GoalPlanner _planner;

    public PersonalGoalsQueries(
        IPersonalGoalRepository goalRepository,
        IQuizAttemptRepository quizAttemptRepository,
        ILocationChallengeAttemptRepository locationChallengeAttemptRepository,
        ISocialChallengeRunRepository socialChallengeRunRepository,
        ITreasureHuntAttemptRepository treasureHuntAttemptRepository,
        XpGainCollector gainCollector,
        GoalPlanner planner)
    {
        _goalRepository = goalRepository;
        _quizAttemptRepository = quizAttemptRepository;
        _locationChallengeAttemptRepository = locationChallengeAttemptRepository;
        _socialChallengeRunRepository = socialChallengeRunRepository;
        _treasureHuntAttemptRepository = treasureHuntAttemptRepository;
        _gainCollector = gainCollector;
        _planner = planner;
    }

    public async Task<ActivePersonalGoalsDto> GetActiveAsync(Guid playerId)
    {
        var now = DateTime.UtcNow;
        var playerGoals = await _goalRepository.GetAllByPlayerAsync(playerId);
        var since = playerGoals.Count == 0 ? now : playerGoals.Min(goal => goal.CreatedAt);
        var gains = await GetGainsAsync(playerId, since);

        var activeGoals = playerGoals
            .Select(goal => new { Goal = goal, Progress = goal.ProgressFrom(gains) })
            .Where(entry => entry.Goal.StateAt(entry.Progress, now) == GoalState.Active)
            .OrderBy(entry => entry.Goal.Deadline)
            .Select(entry => new PersonalGoalDto(
                entry.Goal.Id, entry.Goal.Type, entry.Goal.TargetValue, entry.Progress.Value, entry.Goal.Deadline))
            .ToList();
        return new ActivePersonalGoalsDto(activeGoals, _planner.CanSet(playerGoals, gains, now));
    }

    private async Task<List<XpGain>> GetGainsAsync(Guid playerId, DateTime since)
    {
        var quizAttempts = await _quizAttemptRepository.GetSolvedByPlayerSinceAsync(playerId, since);
        var locationChallengeAttempts = await _locationChallengeAttemptRepository.GetSolvedByPlayerSinceAsync(playerId, since);
        var socialChallengeRuns = await _socialChallengeRunRepository.GetSolvedByPlayerSinceAsync(playerId, since);
        var treasureHuntAttempts = await _treasureHuntAttemptRepository.GetCompletedByPlayerSinceAsync(playerId, since);

        return _gainCollector.Collect(playerId, quizAttempts, locationChallengeAttempts, socialChallengeRuns, treasureHuntAttempts);
    }
}
