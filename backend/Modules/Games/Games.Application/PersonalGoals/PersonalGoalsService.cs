using Games.Application.LocationChallengeAttempts;
using Games.Application.PeakConquestRegistrations;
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
    private readonly IPeakConquestRegistrationRepository _peakConquestRegistrationRepository;
    private readonly ITreasureHuntAttemptRepository _treasureHuntAttemptRepository;
    private readonly XpGainCollector _gainCollector;
    private readonly GoalPlanner _planner;
    private readonly IUnitOfWork _unitOfWork;

    public PersonalGoalsService(
        IPersonalGoalRepository goalRepository,
        IQuizAttemptRepository quizAttemptRepository,
        ILocationChallengeAttemptRepository locationChallengeAttemptRepository,
        ISocialChallengeRunRepository socialChallengeRunRepository,
        IPeakConquestRegistrationRepository peakConquestRegistrationRepository,
        ITreasureHuntAttemptRepository treasureHuntAttemptRepository,
        XpGainCollector gainCollector,
        GoalPlanner planner,
        IUnitOfWork unitOfWork)
    {
        _goalRepository = goalRepository;
        _quizAttemptRepository = quizAttemptRepository;
        _locationChallengeAttemptRepository = locationChallengeAttemptRepository;
        _socialChallengeRunRepository = socialChallengeRunRepository;
        _peakConquestRegistrationRepository = peakConquestRegistrationRepository;
        _treasureHuntAttemptRepository = treasureHuntAttemptRepository;
        _gainCollector = gainCollector;
        _planner = planner;
        _unitOfWork = unitOfWork;
    }

    // Only the active goals are counted, and a goal whose deadline has passed cannot be active, so the gains are read
    // from the oldest goal whose deadline is still ahead. The other goals get a progress from too few gains, but are
    // not active either way.
    public async Task<Guid> CreateAsync(Guid playerId, CreatePersonalGoalDto dto)
    {
        var now = DateTime.UtcNow;
        var playerGoals = await _goalRepository.GetAllByPlayerAsync(playerId);
        var unexpiredGoals = playerGoals.Where(goal => goal.Deadline > now).ToList();
        var since = unexpiredGoals.Count == 0 ? now : unexpiredGoals.Min(goal => goal.CreatedAt);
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

    // The same method is in PersonalGoalsQueries. A change to what counts as a gain is made in both, and in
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
