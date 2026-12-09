using Shared.Domain.Exceptions;

namespace Games.Domain.PersonalGoals;

public sealed class GoalPlanner
{
    private const int MaximumActiveGoals = 5;

    public PersonalGoal Set(
        Guid playerId,
        GoalType type,
        int targetValue,
        DateTime deadline,
        List<PersonalGoal> playerGoals,
        List<XpGain> gains,
        DateTime now)
    {
        if (!CanSet(playerGoals, gains, now))
        {
            throw new DomainException($"You already have {MaximumActiveGoals} active goals. Delete or complete one before you set a new goal.");
        }

        return new PersonalGoal(playerId, type, targetValue, deadline, now);
    }

    // Completed and expired goals are kept, so the state of each goal is derived before the active ones are counted.
    public bool CanSet(List<PersonalGoal> playerGoals, List<XpGain> gains, DateTime now)
    {
        var activeCount = playerGoals.Count(goal => goal.StateAt(goal.ProgressFrom(gains), now) == GoalState.Active);
        return activeCount < MaximumActiveGoals;
    }
}
