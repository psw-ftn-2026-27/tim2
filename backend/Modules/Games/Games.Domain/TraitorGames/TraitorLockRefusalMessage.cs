namespace Games.Domain.TraitorGames;

// The one place where the text of a TraitorLockRefusal is written.
public static class TraitorLockRefusalMessage
{
    public static string For(TraitorLockRefusal refusal)
    {
        return refusal switch
        {
            TraitorLockRefusal.NoLocksLeft => "You have used all of your locks.",
            TraitorLockRefusal.PointLockedOrPending => "This point is already locked or about to be locked.",
            _ => "It is too late for a lock to start before the end of the task phase."
        };
    }
}
