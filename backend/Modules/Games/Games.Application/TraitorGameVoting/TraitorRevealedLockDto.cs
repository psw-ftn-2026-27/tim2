namespace Games.Application.TraitorGameVoting;

// A lock that started, with the players who were in range of the point when the traitor activated it. PointName is
// empty only when the quiz no longer exists.
public sealed record TraitorRevealedLockDto(string? PointName, DateTime StartsAt, List<Guid> PlayersInRangeIds);
