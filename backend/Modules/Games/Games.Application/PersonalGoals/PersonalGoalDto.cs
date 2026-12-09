using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed record PersonalGoalDto(
    Guid Id,
    GoalType Type,
    int TargetValue,
    int Progress,
    DateTime Deadline);
