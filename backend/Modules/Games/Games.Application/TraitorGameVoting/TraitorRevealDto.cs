using Games.Domain.TraitorGames;

namespace Games.Application.TraitorGameVoting;

// Returned only for a finished game. The players are given by ID; their names come with the game itself. Locks holds
// only the locks that started in the task phase.
public sealed record TraitorRevealDto(
    TraitorGameWinner Winner,
    Guid TraitorId,
    bool IsTraitorFound,
    int SolvedTeamTaskCount,
    int TeamTaskCount,
    List<TraitorRevealedVoteDto> Votes,
    List<TraitorRevealedLockDto> Locks);
