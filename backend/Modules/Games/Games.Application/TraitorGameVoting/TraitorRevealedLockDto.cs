namespace Games.Application.TraitorGameVoting;

// A lock that started, with the players who were in range of the point when the traitor activated it and when it started.
// PlayersInRangeAtStartIds is null when that was not recorded, and empty when nobody was in range. PointName is empty
// only when the quiz no longer exists.
public sealed record TraitorRevealedLockDto(
    string? PointName,
    DateTime StartsAt,
    List<Guid> PlayersInRangeIds,
    List<Guid>? PlayersInRangeAtStartIds);
