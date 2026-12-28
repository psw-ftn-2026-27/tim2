using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceAlerts;

// The limit spans all active alerts of one user, so it lives here rather than in a single aggregate.
public sealed class PriceAlertLimit
{
    public const int MaxActivePerUser = 10;

    public void EnsureRoomForAnother(int usersActiveAlertCount)
    {
        if (usersActiveAlertCount >= MaxActivePerUser)
        {
            throw new DomainException($"You can have at most {MaxActivePerUser} active price alerts.");
        }
    }
}
