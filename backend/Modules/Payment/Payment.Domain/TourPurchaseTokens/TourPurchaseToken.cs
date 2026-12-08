using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.TourPurchaseTokens;

public sealed class TourPurchaseToken : AggregateRoot
{
    public const int RefundDays = 14;

    public Guid BuyerId { get; private set; }
    public Guid TourId { get; private set; }
    public string Name { get; private set; }
    public int Price { get; private set; }
    public DateTime PurchasedAt { get; private set; }
    // Bought in a bundle or at a discount; such a purchase cannot be refunded.
    public bool IsReducedPrice { get; private set; }
    public DateTime? RefundedAt { get; private set; }

    private TourPurchaseToken()
    {
        Name = null!;
    }

    public TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price, bool isReducedPrice = false) : base(Guid.NewGuid())
    {
        BuyerId = buyerId;
        TourId = tourId;
        Name = name;
        Price = price;
        PurchasedAt = DateTime.UtcNow;
        IsReducedPrice = isReducedPrice;
    }

    // The last moment the purchase can still be refunded.
    public DateTime RefundDeadline()
    {
        return PurchasedAt.AddDays(RefundDays);
    }

    // Whether the tour is started is a fact from Exploration, so the caller passes it in.
    public void Refund(bool isTourStarted, DateTime now)
    {
        if (RefundedAt is not null)
        {
            throw new DomainException("This purchase is already refunded.");
        }
        if (IsReducedPrice)
        {
            throw new DomainException("A tour bought in a bundle or at a discount cannot be refunded.");
        }
        if (isTourStarted)
        {
            throw new DomainException("A tour you have started cannot be refunded.");
        }
        if (now > RefundDeadline())
        {
            throw new DomainException($"A tour can be refunded at most {RefundDays} days after it is bought.");
        }

        RefundedAt = now;
    }
}
