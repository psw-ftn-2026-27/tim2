using Games.Domain.PeakConquests;
using Shared.Domain.Exceptions;

namespace Games.Domain.PeakConquestRegistrations;

public sealed class PeakConquestRemover
{
    // Every registration counts, whatever its state and even if its club was deleted since.
    public void EnsureCanBeDeleted(PeakConquest conquest, bool hasRegistrations)
    {
        conquest.EnsureCanBeDeleted();
        if (hasRegistrations)
        {
            throw new DomainException("A club has registered for this peak conquest, so it cannot be deleted.");
        }
    }
}
