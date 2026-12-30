namespace Games.Domain.TraitorGames;

// The rules of the locks of one Traitor game, worked out from the locks, the settings and the end of the task phase.
// It stores nothing and changes nothing: TraitorGame makes a new one on every call, because a lock and an answer
// change what it would answer.
public sealed class TraitorGameLocks
{
    private readonly IReadOnlyList<TraitorPointLock> _locks;
    private readonly TraitorGameSettings _settings;
    // The actual end of the task phase, so once everyone has answered no lock can start or last any more.
    private readonly DateTime? _taskPhaseEnd;

    internal TraitorGameLocks(IReadOnlyList<TraitorPointLock> locks, TraitorGameSettings settings, DateTime? taskPhaseEnd)
    {
        _locks = locks;
        _settings = settings;
        _taskPhaseEnd = taskPhaseEnd;
    }

    // A lock that never started still counts as used.
    public int RemainingLocks()
    {
        return _settings.LockCount - _locks.Count;
    }

    // The lock on the point that is pending or lasts now; empty when there is none.
    public TraitorPointLock? PendingOrActiveLock(Guid quizId, DateTime now)
    {
        return _locks.FirstOrDefault(pointLock => pointLock.QuizId == quizId && pointLock.IsPendingOrActive(now));
    }

    // Empty when nothing stands in the way.
    public TraitorLockRefusal? LockRefusalReason(Guid quizId, DateTime now)
    {
        if (RemainingLocks() <= 0)
        {
            return TraitorLockRefusal.NoLocksLeft;
        }
        if (PendingOrActiveLock(quizId, now) is not null)
        {
            return TraitorLockRefusal.PointLockedOrPending;
        }
        var startsBeforeTaskPhaseEnds = now + _settings.LockDelay < _taskPhaseEnd;
        if (!startsBeforeTaskPhaseEnds)
        {
            return TraitorLockRefusal.TooLate;
        }
        return null;
    }

    // The locks everyone may see: those that have started. A lock that had not started by the end of the task phase,
    // also when the phase ended early, does not count.
    public IReadOnlyList<TraitorPointLock> StartedLocks(DateTime now)
    {
        return StartedInTaskPhase().Where(pointLock => pointLock.StartsAt <= now).ToList();
    }

    // Empty when no lock on the point lasts now. Once the task phase has ended, also early, no lock lasts any more,
    // even when its end has not passed.
    public TraitorPointLock? ActiveLock(Guid quizId, DateTime now)
    {
        if (!(now < _taskPhaseEnd))
        {
            return null;
        }
        return _locks.FirstOrDefault(pointLock => pointLock.QuizId == quizId && pointLock.IsActive(now));
    }

    // The locks that started without a record of who was in range then. Only while a lock lasts, because later positions
    // say nothing about its start; when the task phase ended early, the lock's planned end still counts.
    internal IReadOnlyList<TraitorPointLock> AwaitingStartRecord(DateTime now)
    {
        return StartedInTaskPhase()
            .Where(pointLock => pointLock.PlayersInRangeAtStartIds is null && pointLock.IsActive(now))
            .ToList();
    }

    // Every lock that started before the end of the task phase, whatever the time now; the outcome counts these.
    internal IReadOnlyList<TraitorPointLock> StartedInTaskPhase()
    {
        return _locks.Where(pointLock => pointLock.StartsAt < _taskPhaseEnd).ToList();
    }
}
