using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGamePlaying;

// Only the role and the tasks of the player who asks; neither the traitor nor the tasks and votes of the others,
// and no progress of the team. Status is the phase of the game as stored: InProgress is the task phase, Voting the
// voting, Finished the reveal and Cancelled a game the traitor left. Voting is filled only while the game is in the
// voting. StartedLocks holds only the locks that have started, never one that is still pending.
// Of a cancelled game only the first four values and TraitorName are filled, and for a player who left the game only
// the first four; everything else is empty. A cancelled game is shown as such also to a player who left it before.
public sealed record TraitorGameDto
{
    public required Guid GameId { get; init; }
    public required Guid ChallengeId { get; init; }
    public required TraitorGameStatus Status { get; init; }
    public required bool HasLeft { get; init; }
    public string? TraitorName { get; init; }
    public bool? IsTraitor { get; init; }
    public List<TraitorTaskDto> Tasks { get; init; } = [];
    public List<TraitorPlayerDto> Players { get; init; } = [];
    public DateTime? TasksEndAt { get; init; }
    public bool IsInTaskPhase { get; init; }
    public int? TraitorAbsenceLimitInMinutes { get; init; }
    public TraitorVotingDto? Voting { get; init; }
    public List<TraitorStartedLockDto> StartedLocks { get; init; } = [];
}
