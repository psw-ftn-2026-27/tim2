using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceAlerts;

// The limit spans all alerts of one user, so it lives here rather than in a single aggregate.
public sealed class PriceAlertLimit
{
    public const int MaxPerUser = 10;

    public void EnsureRoomForAnother(int usersAlertCount)
    {
        if (usersAlertCount >= MaxPerUser)
        {
            throw new DomainException($"You can have at most {MaxPerUser} price alerts.");
        }
    }
}
