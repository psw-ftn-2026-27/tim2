using Shared.Domain;

namespace Games.Application.PersonalGoals;

// The statistics cover all the player's ended goals, not only the goals on this page.
public sealed record PersonalGoalHistoryDto(
    List<GoalTypeStatisticsDto> Statistics,
    PageResult<EndedPersonalGoalDto> Goals);
