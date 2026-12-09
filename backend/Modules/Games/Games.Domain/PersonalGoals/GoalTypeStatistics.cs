namespace Games.Domain.PersonalGoals;

// The count of completed goals, the rate and the average are all derived from the same durations, so they cannot
// disagree. A value that cannot be computed is null, never 0.
public sealed record GoalTypeStatistics
{
    private readonly List<TimeSpan> _completionDurations;

    public GoalType Type { get; }
    public int ExpiredCount { get; }
    public int CompletedCount => _completionDurations.Count;

    public GoalTypeStatistics(GoalType type, int expiredCount, List<TimeSpan> completionDurations)
    {
        Type = type;
        ExpiredCount = expiredCount;
        _completionDurations = completionDurations;
    }

    // Completed goals divided by completed and expired goals together; null when the type has no ended goal.
    public double? CompletionRate
    {
        get
        {
            var endedCount = CompletedCount + ExpiredCount;
            return endedCount == 0 ? null : (double)CompletedCount / endedCount;
        }
    }

    // Only completed goals have a duration, so expired goals do not lower the average.
    public TimeSpan? AverageCompletionDuration
    {
        get
        {
            return CompletedCount == 0
                ? null
                : TimeSpan.FromTicks((long)_completionDurations.Average(duration => duration.Ticks));
        }
    }
}
