using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PersonalGoals;

// Holds only what the player sets. The progress and the state are derived from the player's XP gains each time.
public sealed class PersonalGoal : AggregateRoot
{
    public Guid PlayerId { get; private set; }
    public GoalType Type { get; private set; }
    public int TargetValue { get; private set; }
    public DateTime Deadline { get; private set; }
    public DateTime CreatedAt { get; private set; }
    // Set only when a change makes the target value equal to the progress; a gain that reaches it is not written here.
    public DateTime? CompletedAt { get; private set; }

    private PersonalGoal() { }

    public PersonalGoal(Guid playerId, GoalType type, int targetValue, DateTime deadline, DateTime now)
        : base(Guid.NewGuid())
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("The goal type is not known.");
        }
        EnsureIsValid(targetValue, deadline, now);

        PlayerId = playerId;
        Type = type;
        TargetValue = targetValue;
        Deadline = deadline;
        CreatedAt = now;
    }

    // Counts only the gains between setting the goal and its deadline that brought XP, in the order they were earned.
    public GoalProgress ProgressFrom(IEnumerable<XpGain> gains)
    {
        var counted = gains
            .Where(gain => gain.Xp > 0 && gain.EarnedAt >= CreatedAt && gain.EarnedAt < Deadline && Counts(gain))
            .OrderBy(gain => gain.EarnedAt);

        var value = 0;
        DateTime? reachedAt = null;
        foreach (var gain in counted)
        {
            value += Type == GoalType.CollectXp ? gain.Xp : 1;
            if (reachedAt is null && value >= TargetValue)
            {
                reachedAt = gain.EarnedAt;
            }
        }
        return new GoalProgress(value, reachedAt);
    }

    // The progress counts only gains before the deadline, so a goal it reached stays completed after the deadline.
    public GoalState StateAt(GoalProgress progress, DateTime now)
    {
        if (CompletedAt is not null || progress.ReachedAt is not null)
        {
            return GoalState.Completed;
        }
        return now >= Deadline ? GoalState.Expired : GoalState.Active;
    }

    // The only home of the completion time: a goal completed by a change was completed at the change, even when an
    // earlier gain had already reached the target value; otherwise at the gain that reached it.
    public DateTime? CompletionTime(GoalProgress progress)
    {
        return CompletedAt ?? progress.ReachedAt;
    }

    public TimeSpan? CompletionDuration(GoalProgress progress)
    {
        return CompletionTime(progress) - CreatedAt;
    }

    // A completed goal ended when it was completed and an expired one at its deadline; an active goal has not ended.
    public DateTime? EndedAt(GoalProgress progress, DateTime now)
    {
        return StateAt(progress, now) switch
        {
            GoalState.Completed => CompletionTime(progress),
            GoalState.Expired => Deadline,
            _ => null
        };
    }

    public void Update(int targetValue, DateTime deadline, GoalProgress progress, DateTime now)
    {
        EnsureIsActive(progress, now);
        EnsureIsValid(targetValue, deadline, now);
        if (targetValue < progress.Value)
        {
            throw new DomainException($"The target value cannot be less than the current progress of {progress.Value}.");
        }

        TargetValue = targetValue;
        Deadline = deadline;
        if (targetValue == progress.Value)
        {
            CompletedAt = now;
        }
    }

    public void EnsureCanBeDeleted(GoalProgress progress, DateTime now)
    {
        EnsureIsActive(progress, now);
    }

    private bool Counts(XpGain gain)
    {
        return Type switch
        {
            GoalType.CollectXp => true,
            GoalType.SolveQuizzes => gain.Source == XpSource.Quiz,
            GoalType.SolveLocationChallenges => gain.Source == XpSource.LocationChallenge,
            GoalType.SolveSocialChallenges => gain.Source == XpSource.SocialChallenge,
            GoalType.CompleteTreasureHunts => gain.Source == XpSource.TreasureHunt,
            _ => false
        };
    }

    private void EnsureIsActive(GoalProgress progress, DateTime now)
    {
        if (StateAt(progress, now) != GoalState.Active)
        {
            throw new DomainException("Only an active goal can be changed or deleted.");
        }
    }

    private static void EnsureIsValid(int targetValue, DateTime deadline, DateTime now)
    {
        if (targetValue < 1)
        {
            throw new DomainException("The target value must be a positive whole number.");
        }
        if (deadline <= now)
        {
            throw new DomainException("The deadline must be in the future.");
        }
    }
}
