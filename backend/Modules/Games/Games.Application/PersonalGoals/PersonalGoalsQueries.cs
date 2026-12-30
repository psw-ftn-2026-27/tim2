using Games.Application.LocationChallengeAttempts;
using Games.Application.PeakConquestRegistrations;
using Games.Application.QuizAttempts;
using Games.Application.SocialChallengeRuns;
using Games.Application.TreasureHuntAttempts;
using Games.Domain.PersonalGoals;
using Shared.Domain;

namespace Games.Application.PersonalGoals;

// The progress and the state of a goal are derived values that are never saved, so this class is an exception under
// rule 3 of backend/AGENTS.md: it loads the aggregates and asks each goal for its progress and state. It is not a list
// read and must not be copied where the state is saved; such a list is projected through a read repository.
// A player has few goals, so loading all of them does not need paging.
public sealed class PersonalGoalsQueries
{
    private readonly IPersonalGoalRepository _goalRepository;
    private readonly IQuizAttemptRepository _quizAttemptRepository;
    private readonly ILocationChallengeAttemptRepository _locationChallengeAttemptRepository;
    private readonly ISocialChallengeRunRepository _socialChallengeRunRepository;
    private readonly IPeakConquestRegistrationRepository _peakConquestRegistrationRepository;
    private readonly ITreasureHuntAttemptRepository _treasureHuntAttemptRepository;
    private readonly XpGainCollector _gainCollector;
    private readonly GoalPlanner _planner;
    private readonly GoalStatisticsCalculator _statisticsCalculator;

    public PersonalGoalsQueries(
        IPersonalGoalRepository goalRepository,
        IQuizAttemptRepository quizAttemptRepository,
        ILocationChallengeAttemptRepository locationChallengeAttemptRepository,
        ISocialChallengeRunRepository socialChallengeRunRepository,
        IPeakConquestRegistrationRepository peakConquestRegistrationRepository,
        ITreasureHuntAttemptRepository treasureHuntAttemptRepository,
        XpGainCollector gainCollector,
        GoalPlanner planner,
        GoalStatisticsCalculator statisticsCalculator)
    {
        _goalRepository = goalRepository;
        _quizAttemptRepository = quizAttemptRepository;
        _locationChallengeAttemptRepository = locationChallengeAttemptRepository;
        _socialChallengeRunRepository = socialChallengeRunRepository;
        _peakConquestRegistrationRepository = peakConquestRegistrationRepository;
        _treasureHuntAttemptRepository = treasureHuntAttemptRepository;
        _gainCollector = gainCollector;
        _planner = planner;
        _statisticsCalculator = statisticsCalculator;
    }

    // A goal whose deadline has passed cannot be active, so the gains are read only from the oldest goal whose deadline
    // is still ahead. The other goals get a progress from too few gains, but are left out as not active either way.
    public async Task<ActivePersonalGoalsDto> GetActiveAsync(Guid playerId)
    {
        var now = DateTime.UtcNow;
        var playerGoals = await _goalRepository.GetAllByPlayerAsync(playerId);
        var unexpiredGoals = playerGoals.Where(goal => goal.Deadline > now).ToList();
        var since = unexpiredGoals.Count == 0 ? now : unexpiredGoals.Min(goal => goal.CreatedAt);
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

    // The statistics need every ended goal of the player anyway, so all goals are loaded and the page is cut in memory.
    // Unlike the active goals, the gains are read from the oldest of all goals, so every ended goal gets its true progress.
    public async Task<PersonalGoalHistoryDto> GetHistoryAsync(Guid playerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var now = DateTime.UtcNow;
        var playerGoals = await _goalRepository.GetAllByPlayerAsync(playerId);
        var since = playerGoals.Count == 0 ? now : playerGoals.Min(goal => goal.CreatedAt);
        var gains = await GetGainsAsync(playerId, since);

        var statistics = _statisticsCalculator.Calculate(playerGoals, gains, now)
            .Select(typeStatistics => new GoalTypeStatisticsDto(
                typeStatistics.Type, typeStatistics.CompletionRate, typeStatistics.AverageCompletionDuration))
            .ToList();

        var endedGoals = playerGoals
            .Select(goal => new { Goal = goal, Progress = goal.ProgressFrom(gains) })
            .Select(entry => new { entry.Goal, entry.Progress, EndedAt = entry.Goal.EndedAt(entry.Progress, now) })
            .Where(entry => entry.EndedAt is not null)
            .OrderByDescending(entry => entry.EndedAt)
            .ToList();
        var pageGoals = endedGoals
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(entry => new EndedPersonalGoalDto(
                entry.Goal.Id,
                entry.Goal.Type,
                entry.Goal.TargetValue,
                entry.Progress.Value,
                entry.Goal.Deadline,
                entry.Goal.StateAt(entry.Progress, now),
                entry.Goal.CompletionTime(entry.Progress)))
            .ToList();

        return new PersonalGoalHistoryDto(statistics, new PageResult<EndedPersonalGoalDto>(pageGoals, endedGoals.Count));
    }

    // The same method is in PersonalGoalsService. A change to what counts as a gain is made in both, and in
    // XpHistoryReadRepository too, so the goals and the XP history agree.
    private async Task<List<XpGain>> GetGainsAsync(Guid playerId, DateTime since)
    {
        var quizAttempts = await _quizAttemptRepository.GetSolvedByPlayerSinceAsync(playerId, since);
        var locationChallengeAttempts = await _locationChallengeAttemptRepository.GetSolvedByPlayerSinceAsync(playerId, since);
        var socialChallengeRuns = await _socialChallengeRunRepository.GetSolvedByPlayerSinceAsync(playerId, since);
        var peakConquestRegistrations = await _peakConquestRegistrationRepository.GetAwardedToPlayerSinceAsync(playerId, since);
        var treasureHuntAttempts = await _treasureHuntAttemptRepository.GetCompletedByPlayerSinceAsync(playerId, since);

        return _gainCollector.Collect(
            playerId, quizAttempts, locationChallengeAttempts, socialChallengeRuns, peakConquestRegistrations, treasureHuntAttempts);
    }
}
