namespace Games.Domain.PersonalGoals;

// ReachedAt is the time of the gain with which the progress reached the target value, or null while it has not.
public sealed record GoalProgress(int Value, DateTime? ReachedAt);
