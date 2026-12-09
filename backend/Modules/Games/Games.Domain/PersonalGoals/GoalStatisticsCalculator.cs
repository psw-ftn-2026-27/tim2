namespace Games.Domain.PersonalGoals;

public sealed class GoalStatisticsCalculator
{
    // Every type gets statistics, also a type the player never set a goal of. Active goals have not ended, so they are
    // left out.
    public List<GoalTypeStatistics> Calculate(List<PersonalGoal> playerGoals, List<XpGain> gains, DateTime now)
    {
        var endedGoals = playerGoals
            .Select(goal => new { Goal = goal, Progress = goal.ProgressFrom(gains) })
            .Select(entry => new { entry.Goal, entry.Progress, State = entry.Goal.StateAt(entry.Progress, now) })
            .Where(entry => entry.State != GoalState.Active)
            .ToList();

        return Enum.GetValues<GoalType>()
            .Select(type => new GoalTypeStatistics(
                type,
                endedGoals.Count(entry => entry.Goal.Type == type && entry.State == GoalState.Expired),
                endedGoals
                    .Where(entry => entry.Goal.Type == type && entry.State == GoalState.Completed)
                    .Select(entry => entry.Goal.CompletionDuration(entry.Progress)!.Value)
                    .ToList()))
            .ToList();
    }
}
