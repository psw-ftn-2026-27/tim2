using Games.Domain.HiddenPoints;
using Games.Domain.Locations;
using Games.Domain.TreasureHunts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

public sealed class TreasureHuntAttempt : AggregateRoot
{
    private static readonly TimeSpan TimeToSolveNextChallenge = TimeSpan.FromHours(24);

    private readonly List<SolvedChallenge> _solvedChallenges = [];

    public Guid TreasureHuntId { get; private set; }
    public Guid PlayerId { get; private set; }
    public TreasureHuntAttemptStatus Status { get; private set; }
    public TreasureHuntAbandonReason? AbandonReason { get; private set; }
    public DateTime StartedAt { get; private set; }
    // 0 is the quiz and 1 to N are the location challenges in their order; once the attempt is completed it equals N + 1.
    public int CurrentChallengeIndex { get; private set; }
    public DateTime DeadlineAt { get; private set; }
    public IReadOnlyList<SolvedChallenge> SolvedChallenges => _solvedChallenges;
    public QuizProgress QuizProgress { get; private set; }
    // Cleared when the attempt moves to the next challenge.
    public LocationChallengeProgress LocationChallengeProgress { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? AbandonedAt { get; private set; }
    public int? AwardedXp { get; private set; }

    private TreasureHuntAttempt()
    {
        QuizProgress = null!;
        LocationChallengeProgress = null!;
    }

    // Starting the treasure hunt activates its quiz, so the start is also the moment the first challenge is activated.
    public TreasureHuntAttempt(Guid treasureHuntId, Guid playerId, DateTime startedAt)
        : base(Guid.NewGuid())
    {
        TreasureHuntId = treasureHuntId;
        PlayerId = playerId;
        Status = TreasureHuntAttemptStatus.InProgress;
        StartedAt = startedAt;
        CurrentChallengeIndex = 0;
        DeadlineAt = startedAt + TimeToSolveNextChallenge;
        QuizProgress = QuizProgress.NotStarted();
        LocationChallengeProgress = LocationChallengeProgress.NotActivated();
    }

    // An attempt whose deadline passed counts as abandoned, even before the Abandoned status is written.
    public bool IsInProgress(DateTime now)
    {
        return Status == TreasureHuntAttemptStatus.InProgress && now < DeadlineAt;
    }

    // The photos of a challenge become visible once the challenge before it is solved; the quiz has no challenge before it.
    public bool CanSeeChallenge(int index)
    {
        return index <= CurrentChallengeIndex;
    }

    public void AnswerQuizQuestion(int questionIndex, bool isCorrect, int questionCount, DateTime now)
    {
        EnsureIsInProgress(now);
        EnsureQuizIsCurrent();

        QuizProgress = QuizProgress.WithAnswer(questionIndex, isCorrect, questionCount);
        if (QuizProgress.IsSolved())
        {
            SolveCurrentChallenge(now);
        }
    }

    // The deadline is not moved, so the time of the treasure hunt keeps running while the quiz is retried.
    public void RetryQuiz(DateTime now)
    {
        EnsureIsInProgress(now);
        EnsureQuizIsCurrent();
        if (QuizProgress.Result is null)
        {
            throw new DomainException("Answer every question of the quiz before you retry it.");
        }

        QuizProgress = QuizProgress.NotStarted();
    }

    public void ActivateLocationChallenge(IReadOnlyList<HuntLocationChallenge> locationChallenges, Location position, int extraRadiusInMeters, DateTime now)
    {
        EnsureIsInProgress(now);
        var layout = CurrentLayout(locationChallenges);

        LocationChallengeProgress = LocationChallengeProgress.Activate(layout, position, extraRadiusInMeters);
    }

    public void DiscoverPoints(IReadOnlyList<HuntLocationChallenge> locationChallenges, Location position, int treasureHuntXp, DateTime now)
    {
        EnsureIsInProgress(now);
        var layout = CurrentLayout(locationChallenges);

        LocationChallengeProgress = LocationChallengeProgress.WithDiscoveriesAt(layout, position);
        if (LocationChallengeProgress.IsSolved(layout))
        {
            SolveCurrentChallenge(now);
            CompleteIfLastChallengeSolved(locationChallenges.Count, treasureHuntXp, now);
        }
    }

    public void Abandon(DateTime now)
    {
        EnsureIsInProgress(now);

        Status = TreasureHuntAttemptStatus.Abandoned;
        AbandonReason = TreasureHuntAbandonReason.ByPlayer;
        AbandonedAt = now;
    }

    // The attempt was abandoned when its deadline passed, so that moment is written as the time it was abandoned.
    public void AbandonIfExpired(DateTime now)
    {
        if (Status != TreasureHuntAttemptStatus.InProgress || now < DeadlineAt)
        {
            return;
        }

        Status = TreasureHuntAttemptStatus.Abandoned;
        AbandonReason = TreasureHuntAbandonReason.Expired;
        AbandonedAt = DeadlineAt;
    }

    private void EnsureIsInProgress(DateTime now)
    {
        if (Status != TreasureHuntAttemptStatus.InProgress)
        {
            throw new DomainException("This treasure hunt attempt is no longer in progress.");
        }
        if (now >= DeadlineAt)
        {
            throw new DomainException("The deadline for the next challenge has passed, so this attempt is abandoned. Start the treasure hunt again.");
        }
    }

    private void EnsureQuizIsCurrent()
    {
        if (CurrentChallengeIndex != 0)
        {
            throw new DomainException("You have already solved the quiz of this treasure hunt.");
        }
    }

    private HiddenPointLayout CurrentLayout(IReadOnlyList<HuntLocationChallenge> locationChallenges)
    {
        if (CurrentChallengeIndex == 0)
        {
            throw new DomainException("Solve the quiz of the treasure hunt before its location challenges.");
        }

        return locationChallenges[CurrentChallengeIndex - 1].Layout;
    }

    private void SolveCurrentChallenge(DateTime now)
    {
        _solvedChallenges.Add(new SolvedChallenge(CurrentChallengeIndex, now));
        CurrentChallengeIndex++;
        DeadlineAt = now + TimeToSolveNextChallenge;
        LocationChallengeProgress = LocationChallengeProgress.NotActivated();
    }

    // The quiz is challenge 0, so the last location challenge is solved when the index moves past the count.
    private void CompleteIfLastChallengeSolved(int locationChallengeCount, int treasureHuntXp, DateTime now)
    {
        if (CurrentChallengeIndex <= locationChallengeCount)
        {
            return;
        }

        Status = TreasureHuntAttemptStatus.Completed;
        CompletedAt = now;
        AwardedXp = treasureHuntXp;
    }
}
