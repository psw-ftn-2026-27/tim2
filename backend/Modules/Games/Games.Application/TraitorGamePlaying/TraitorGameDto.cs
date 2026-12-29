namespace Games.Application.TraitorGamePlaying;

// Only the role and the tasks of the player who asks; neither the traitor nor the tasks of the others,
// and no progress of the team.
public sealed record TraitorGameDto(
    Guid GameId,
    bool IsTraitor,
    List<TraitorTaskDto> Tasks,
    List<string> Players,
    DateTime TasksEndAt,
    bool IsInTaskPhase);
