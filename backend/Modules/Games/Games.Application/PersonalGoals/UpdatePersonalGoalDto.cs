namespace Games.Application.PersonalGoals;

// The type of a goal cannot be changed, so only the target value and the deadline are sent.
public sealed record UpdatePersonalGoalDto(
    int TargetValue,
    DateTime Deadline);
