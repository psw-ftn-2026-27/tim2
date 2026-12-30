using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGamePlaying;

// Only the role and the tasks of the player who asks; neither the traitor nor the tasks and votes of the others,
// and no progress of the team. Status is the phase of the game as stored: InProgress is the task phase, Voting the
// voting and Finished the reveal. Voting is filled only while the game is in the voting. StartedLocks holds only the
// locks that have started, never one that is still pending.
public sealed record TraitorGameDto(
    Guid GameId,
    bool IsTraitor,
    List<TraitorTaskDto> Tasks,
    List<TraitorPlayerDto> Players,
    DateTime TasksEndAt,
    bool IsInTaskPhase,
    TraitorGameStatus Status,
    TraitorVotingDto? Voting,
    List<TraitorStartedLockDto> StartedLocks);
