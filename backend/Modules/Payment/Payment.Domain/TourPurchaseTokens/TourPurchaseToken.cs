using Shared.Domain;

namespace Payment.Domain.TourPurchaseTokens;

public sealed class TourPurchaseToken : AggregateRoot
{
    public Guid BuyerId { get; private set; }
    public Guid TourId { get; private set; }
    public string Name { get; private set; }
    public int Price { get; private set; }
    public DateTime PurchasedAt { get; private set; }
    // Set only on the tour a coupon discounted; Price stays the full price.
    public string? CouponCode { get; private set; }
    public int? CouponDiscount { get; private set; }

    private TourPurchaseToken()
    {
        Name = null!;
    }

    public TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price)
        : this(buyerId, tourId, name, price, DateTime.UtcNow)
    {
    }

    public TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price, string couponCode, int couponDiscount)
        : this(buyerId, tourId, name, price, DateTime.UtcNow)
    {
        CouponCode = couponCode;
        CouponDiscount = couponDiscount;
    }

    // A purchase made at a given moment (UTC), so that one can be recorded as of a past day.
    public TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price, DateTime purchasedAt) : base(Guid.NewGuid())
    {
        BuyerId = buyerId;
        TourId = tourId;
        Name = name;
        Price = price;
        PurchasedAt = purchasedAt;
    }
}
