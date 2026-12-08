using Games.Application.LocationChallengeAttempts;
using Games.Application.QuizAttempts;
using Games.Application.SocialChallengeRuns;
using Games.Application.TreasureHuntAttempts;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;

namespace Games.Application.PersonalGoals;

public sealed class PersonalGoalsService
{
    private readonly IPersonalGoalRepository _goalRepository;
    private readonly IQuizAttemptRepository _quizAttemptRepository;
    private readonly ILocationChallengeAttemptRepository _locationChallengeAttemptRepository;
    private readonly ISocialChallengeRunRepository _socialChallengeRunRepository;
    private readonly ITreasureHuntAttemptRepository _treasureHuntAttemptRepository;
    private readonly XpGainCollector _gainCollector;
    private readonly GoalPlanner _planner;
    private readonly IUnitOfWork _unitOfWork;

    public PersonalGoalsService(
        IPersonalGoalRepository goalRepository,
        IQuizAttemptRepository quizAttemptRepository,
        ILocationChallengeAttemptRepository locationChallengeAttemptRepository,
        ISocialChallengeRunRepository socialChallengeRunRepository,
        ITreasureHuntAttemptRepository treasureHuntAttemptRepository,
        XpGainCollector gainCollector,
        GoalPlanner planner,
        IUnitOfWork unitOfWork)
    {
        _goalRepository = goalRepository;
        _quizAttemptRepository = quizAttemptRepository;
        _locationChallengeAttemptRepository = locationChallengeAttemptRepository;
        _socialChallengeRunRepository = socialChallengeRunRepository;
        _treasureHuntAttemptRepository = treasureHuntAttemptRepository;
        _gainCollector = gainCollector;
        _planner = planner;
        _unitOfWork = unitOfWork;
    }

    // The gains are read from the oldest goal on, so the state of every goal the player already has can be derived.
    public async Task<Guid> CreateAsync(Guid playerId, CreatePersonalGoalDto dto)
    {
        var now = DateTime.UtcNow;
        var playerGoals = await _goalRepository.GetAllByPlayerAsync(playerId);
        var since = playerGoals.Count == 0 ? now : playerGoals.Min(goal => goal.CreatedAt);
        var gains = await GetGainsAsync(playerId, since);

        var goal = _planner.Set(playerId, dto.Type, dto.TargetValue, dto.Deadline, playerGoals, gains, now);

        _goalRepository.Add(goal);
        await _unitOfWork.SaveChangesAsync();

        return goal.Id;
    }

    public async Task UpdateAsync(Guid playerId, Guid goalId, UpdatePersonalGoalDto dto)
    {
        var goal = await GetGoalAsync(playerId, goalId);
        var gains = await GetGainsAsync(playerId, goal.CreatedAt);
        var now = DateTime.UtcNow;

        goal.Update(dto.TargetValue, dto.Deadline, goal.ProgressFrom(gains), now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid playerId, Guid goalId)
    {
        var goal = await GetGoalAsync(playerId, goalId);
        var gains = await GetGainsAsync(playerId, goal.CreatedAt);

        goal.EnsureCanBeDeleted(goal.ProgressFrom(gains), DateTime.UtcNow);
        _goalRepository.Remove(goal);
        await _unitOfWork.SaveChangesAsync();
    }

    // A goal of another player is reported as missing, so the player learns nothing about other players' goals.
    private async Task<PersonalGoal> GetGoalAsync(Guid playerId, Guid goalId)
    {
        var goal = await _goalRepository.GetByIdAndPlayerAsync(goalId, playerId);
        if (goal is null)
        {
            throw new NotFoundException($"Goal {goalId} does not exist.");
        }
        return goal;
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
