namespace Games.Application.PersonalGoals;

// CanSetGoal tells the page whether to show the form for a new goal.
public sealed record ActivePersonalGoalsDto(
    List<PersonalGoalDto> Goals,
    bool CanSetGoal);
