using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed record CreatePersonalGoalDto(
    GoalType Type,
    int TargetValue,
    DateTime Deadline);
