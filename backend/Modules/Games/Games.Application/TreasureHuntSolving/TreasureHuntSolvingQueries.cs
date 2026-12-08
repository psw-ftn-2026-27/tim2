using Games.Application.Locations;
using Games.Application.Questions;
using Games.Application.TreasureHuntAttempts;
using Games.Application.TreasureHunts;
using Games.Domain.Locations;
using Games.Domain.TreasureHuntAttempts;
using Games.Domain.TreasureHunts;
using Positions.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.TreasureHuntSolving;

// The phase and the visible photos are derived from the attempt itself, so the aggregates are loaded and nothing is saved.
public sealed class TreasureHuntSolvingQueries
{
    private readonly ITreasureHuntRepository _treasureHuntRepository;
    private readonly ITreasureHuntAttemptRepository _attemptRepository;
    private readonly IPositionsApi _positionsApi;

    public TreasureHuntSolvingQueries(
        ITreasureHuntRepository treasureHuntRepository,
        ITreasureHuntAttemptRepository attemptRepository,
        IPositionsApi positionsApi)
    {
        _treasureHuntRepository = treasureHuntRepository;
        _attemptRepository = attemptRepository;
        _positionsApi = positionsApi;
    }

    public async Task<TreasureHuntProgressDto> GetProgressAsync(Guid treasureHuntId, Guid playerId)
    {
        var treasureHunt = await _treasureHuntRepository.GetByIdAsync(treasureHuntId);
        if (treasureHunt is null)
        {
            throw new NotFoundException($"Treasure hunt {treasureHuntId} does not exist.");
        }
        var attempt = await _attemptRepository.GetLatestAsync(treasureHuntId, playerId);
        var position = await _positionsApi.GetPositionAsync(playerId);
        var now = DateTime.UtcNow;

        var phase = PhaseOf(attempt, now);
        var metersToRange = MetersToRange(treasureHunt, position);
        return attempt is null || phase is TreasureHuntProgressPhase.NotStarted or TreasureHuntProgressPhase.Expired
            ? ToProgressBeforeStart(treasureHunt, phase, metersToRange)
            : ToStartedProgress(treasureHunt, attempt, phase, metersToRange, now);
    }

    private static TreasureHuntProgressPhase PhaseOf(TreasureHuntAttempt? attempt, DateTime now)
    {
        if (attempt is null)
        {
            return TreasureHuntProgressPhase.NotStarted;
        }
        if (attempt.Status == TreasureHuntAttemptStatus.Completed)
        {
            return TreasureHuntProgressPhase.Completed;
        }
        if (attempt.IsInProgress(now))
        {
            return TreasureHuntProgressPhase.InProgress;
        }
        // Still stored as in progress after its deadline. An attempt marked as expired is never the latest one, because
        // only a new start marks it, and that start stores the new attempt in the same save.
        return attempt.Status == TreasureHuntAttemptStatus.InProgress
            ? TreasureHuntProgressPhase.Expired
            : TreasureHuntProgressPhase.NotStarted;
    }

    // Rounded up, so the player is never told a distance shorter than the real one.
    private static int? MetersToRange(TreasureHunt treasureHunt, PositionSummary? position)
    {
        if (position is null)
        {
            return null;
        }
        var distance = treasureHunt.StartLocation.DistanceInMetersTo(new Location(position.Latitude, position.Longitude));
        return (int)Math.Ceiling(Math.Max(0, distance - treasureHunt.Quiz.Location.RangeInMeters));
    }

    private static TreasureHuntProgressDto ToProgressBeforeStart(TreasureHunt treasureHunt, TreasureHuntProgressPhase phase, int? metersToRange)
    {
        return new TreasureHuntProgressDto(
            treasureHunt.Id, treasureHunt.Name, treasureHunt.Description, treasureHunt.Xp, ChallengeCount(treasureHunt),
            phase, metersToRange, null, null, null, null, null, [], null, null);
    }

    private static TreasureHuntProgressDto ToStartedProgress(
        TreasureHunt treasureHunt, TreasureHuntAttempt attempt, TreasureHuntProgressPhase phase, int? metersToRange, DateTime now)
    {
        var isInProgress = phase == TreasureHuntProgressPhase.InProgress;
        return new TreasureHuntProgressDto(
            treasureHunt.Id, treasureHunt.Name, treasureHunt.Description, treasureHunt.Xp, ChallengeCount(treasureHunt),
            phase, metersToRange, attempt.StartedAt, isInProgress ? attempt.DeadlineAt : null,
            (int)((attempt.CompletedAt ?? now) - attempt.StartedAt).TotalMinutes,
            attempt.CompletedAt, attempt.AwardedXp,
            ToSteps(treasureHunt, attempt),
            ToQuiz(treasureHunt.Quiz, attempt.QuizProgress),
            isInProgress ? ToActiveLocationChallenge(treasureHunt, attempt) : null);
    }

    private static int ChallengeCount(TreasureHunt treasureHunt)
    {
        return 1 + treasureHunt.LocationChallenges.Count;
    }

    // A locked step gets no photos, so the photos of a challenge never reach the player before the challenge before it is solved.
    private static List<TreasureHuntStepDto> ToSteps(TreasureHunt treasureHunt, TreasureHuntAttempt attempt)
    {
        var steps = new List<TreasureHuntStepDto> { new(0, treasureHunt.Quiz.Name, StateOf(attempt, 0), []) };
        steps.AddRange(treasureHunt.LocationChallenges.Select((challenge, position) => new TreasureHuntStepDto(
            position + 1,
            challenge.Name,
            StateOf(attempt, position + 1),
            attempt.CanSeeChallenge(position + 1) ? challenge.Layout.HiddenPoints.Select(point => point.ImageUrl).ToList() : null)));
        return steps;
    }

    private static TreasureHuntStepState StateOf(TreasureHuntAttempt attempt, int index)
    {
        if (attempt.SolvedChallenges.Any(solved => solved.Index == index))
        {
            return TreasureHuntStepState.Solved;
        }
        return index == attempt.CurrentChallengeIndex ? TreasureHuntStepState.Active : TreasureHuntStepState.Locked;
    }

    private static HuntQuizProgressDto ToQuiz(HuntQuiz quiz, QuizProgress progress)
    {
        var questions = quiz.Questions.Items;
        var currentQuestion = progress.Result is null && progress.AnsweredCount < questions.Count
            ? new CurrentQuestionDto(
                progress.AnsweredCount,
                questions[progress.AnsweredCount].Text,
                questions[progress.AnsweredCount].Options.Select(option => option.Text).ToList())
            : null;
        return new HuntQuizProgressDto(
            quiz.Name,
            quiz.Instructions,
            questions.Count,
            currentQuestion,
            progress.Result?.Correct,
            progress.Result?.Percentage(),
            progress.Result?.IsSolved());
    }

    private static ActiveLocationChallengeDto? ToActiveLocationChallenge(TreasureHunt treasureHunt, TreasureHuntAttempt attempt)
    {
        if (attempt.CurrentChallengeIndex == 0)
        {
            return null;
        }
        var startLocation = treasureHunt.LocationChallenges[attempt.CurrentChallengeIndex - 1].Layout.StartLocation;
        return new ActiveLocationChallengeDto(
            attempt.CurrentChallengeIndex,
            new LocationDto(startLocation.Latitude, startLocation.Longitude),
            attempt.LocationChallengeProgress.SearchRadiusInMeters,
            attempt.LocationChallengeProgress.DiscoveredPointNumbers.ToList());
    }
}
