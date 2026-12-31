using Payment.Domain.Coupons;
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
    // Bought in a bundle, at a discount or with a coupon; such a purchase cannot be refunded.
    public bool IsReducedPrice { get; private set; }
    // The part of the price a gift card paid; the rest came from the wallet.
    public int GiftCardAmount { get; private set; }
    public DateTime? RefundedAt { get; private set; }
    // Set only on the tour a coupon discounted; Price stays the price before the coupon.
    public string? CouponCode { get; private set; }
    public int? CouponDiscount { get; private set; }

    private TourPurchaseToken()
    {
        Name = null!;
    }

    public TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price)
        : this(buyerId, tourId, name, price, 0, false)
    {
    }

    // A purchase made at a given moment (UTC), so that one can be recorded as of a past day.
    public TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price, DateTime purchasedAt)
        : this(buyerId, tourId, name, price, 0, false)
    {
        PurchasedAt = purchasedAt;
    }

    private TourPurchaseToken(Guid buyerId, Guid tourId, string name, int price, int giftCardAmount, bool isReducedPrice)
        : base(Guid.NewGuid())
    {
        BuyerId = buyerId;
        TourId = tourId;
        Name = name;
        Price = price;
        PurchasedAt = DateTime.UtcNow;
        GiftCardAmount = giftCardAmount;
        IsReducedPrice = isReducedPrice;
    }

    public static TourPurchaseToken PaidWithGiftCard(Guid buyerId, Guid tourId, string name, int price, int giftCardAmount)
    {
        return new TourPurchaseToken(buyerId, tourId, name, price, giftCardAmount, false);
    }

    public static TourPurchaseToken AtReducedPrice(Guid buyerId, Guid tourId, string name, int price)
    {
        return new TourPurchaseToken(buyerId, tourId, name, price, 0, true);
    }

    // A purchase from the cart: a gift card may have paid part of its price, a price cut by a
    // discount or a coupon makes it a reduced-price purchase, and the tour a coupon discounted
    // records the coupon code and the discount.
    public static TourPurchaseToken FromCart(Guid buyerId, Guid tourId, string name, int price, int giftCardAmount, bool isReducedPrice, CouponDiscount? couponDiscount)
    {
        var token = new TourPurchaseToken(buyerId, tourId, name, price, giftCardAmount, isReducedPrice);
        token.CouponCode = couponDiscount?.Code;
        token.CouponDiscount = couponDiscount?.Amount;
        return token;
    }

    // What the buyer paid from the wallet, and so what a refund returns. The price after the coupon,
    // Price - (CouponDiscount ?? 0), is also written in TourPurchaseTokenReadRepository and in the
    // three sales analytics queries; a change to it is made in all of them.
    public int PaidPrice()
    {
        return Price - GiftCardAmount - (CouponDiscount ?? 0);
    }

    // What the tour cost the buyer, the gift card's part included: what a budget plan counts. The same
    // price is written in GetUnrefundedForBudgetAsync of TourPurchaseTokenReadRepository.
    public int PriceAfterCoupon()
    {
        return Price - (CouponDiscount ?? 0);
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
            throw new DomainException("A tour bought in a bundle, at a discount or with a coupon cannot be refunded.");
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
