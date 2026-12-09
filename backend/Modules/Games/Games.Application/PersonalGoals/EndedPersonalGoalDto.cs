using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

// State is Completed or Expired; CompletedAt is set only for a completed goal.
public sealed record EndedPersonalGoalDto(
    Guid Id,
    GoalType Type,
    int TargetValue,
    int Progress,
    DateTime Deadline,
    GoalState State,
    DateTime? CompletedAt);
