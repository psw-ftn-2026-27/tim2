namespace Games.Domain.TraitorGames;

// Why the traitor cannot lock a point now. The text of each reason is in TraitorLockRefusalMessage, so the rejected
// lock and the view of the points show the same message.
public enum TraitorLockRefusal
{
    NoLocksLeft,
    PointLockedOrPending,
    TooLate
}
