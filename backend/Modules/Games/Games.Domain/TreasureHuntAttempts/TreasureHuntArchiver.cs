using Games.Domain.TreasureHunts;
using Shared.Domain.Exceptions;

namespace Games.Domain.TreasureHuntAttempts;

public sealed class TreasureHuntArchiver
{
    // The attempts are those stored as in progress; an attempt whose deadline passed does not stop the archiving.
    public void EnsureCanBeArchived(TreasureHunt treasureHunt, List<TreasureHuntAttempt> attemptsInProgress, DateTime now)
    {
        var count = attemptsInProgress.Count(attempt => attempt.IsInProgress(now));
        if (count > 0)
        {
            throw new DomainException($"The treasure hunt {treasureHunt.Name} cannot be archived while {count} attempts are still in progress.");
        }
    }
}
