namespace Games.Domain.PersonalGoals;

// Derived from the deadline and the progress each time the goal is looked at, so it is never stored.
public enum GoalState
{
    Active,
    Completed,
    Expired
}
