using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PriceAlerts;

// A user's wish to be told when the price of a product falls below the target price.
public sealed class PriceAlert : AggregateRoot
{
    // A price never falls below 0, so a lower target could never be reached.
    public const int MinTargetPrice = 1;

    public Guid UserId { get; private set; }
    public Guid ProductEntityId { get; private set; }
    // Kept so that the alert can still be named once the product is no longer offered.
    public string ProductName { get; private set; }
    public int TargetPrice { get; private set; }
    // Set once the price fell below the target and the user was told; the alert is over then.
    public DateTime? TriggeredAt { get; private set; }

    private PriceAlert()
    {
        ProductName = null!;
    }

    public PriceAlert(Guid userId, Guid productEntityId, string productName, int targetPrice, int currentPrice) : base(Guid.NewGuid())
    {
        UserId = userId;
        ProductEntityId = productEntityId;
        ProductName = productName;
        ChangeTargetPrice(targetPrice, currentPrice);
    }

    public bool IsReachedBy(int currentPrice)
    {
        return currentPrice < TargetPrice;
    }

    public void Trigger(int currentPrice, DateTime now)
    {
        if (TriggeredAt is not null)
        {
            throw new DomainException("This price alert has already been triggered.");
        }
        if (!IsReachedBy(currentPrice))
        {
            throw new DomainException("The price has not fallen below the target price.");
        }

        TriggeredAt = now;
    }

    // The current price is what the product costs today, a fact the caller passes in.
    public void ChangeTargetPrice(int targetPrice, int currentPrice)
    {
        if (TriggeredAt is not null)
        {
            throw new DomainException("A price alert that was triggered can no longer be changed.");
        }
        if (targetPrice < MinTargetPrice)
        {
            throw new DomainException($"A target price must be at least {MinTargetPrice} EC.");
        }
        if (targetPrice >= currentPrice)
        {
            throw new DomainException($"A target price must be below the current price of {currentPrice} EC.");
        }

        TargetPrice = targetPrice;
    }
}
