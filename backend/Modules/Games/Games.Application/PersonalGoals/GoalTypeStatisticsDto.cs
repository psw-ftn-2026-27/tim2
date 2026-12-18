using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

// CompletionRate is a fraction from 0 to 1. A value that cannot be computed is null, never 0.
public sealed record GoalTypeStatisticsDto(
    GoalType Type,
    double? CompletionRate,
    TimeSpan? AverageCompletionDuration);
