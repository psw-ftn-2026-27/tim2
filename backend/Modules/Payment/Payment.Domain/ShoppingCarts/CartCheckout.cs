using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.TourPurchaseTokens;
using Payment.Domain.Wallets;

namespace Payment.Domain.ShoppingCarts;

public sealed class CartCheckout
{
    // The items are bought at the prices of the day: a discount that applies today cuts the price of
    // its tour, so the wallet is charged, the gift card applied and the purchase recorded with what
    // was really paid, not with the price the tour had when it was put in the cart. The coupon then
    // discounts one tour at its price of the day, and the gift card the total lowered by both.
    public List<TourPurchaseToken> Checkout(
        ShoppingCart cart,
        Wallet wallet,
        IReadOnlyCollection<Guid> publishedTourIds,
        IReadOnlyList<Discount> activeDiscounts,
        GiftCard? giftCard,
        Coupon? coupon,
        IReadOnlyList<Product> products,
        DateTime now)
    {
        var cartItems = cart.Checkout(publishedTourIds);
        var reducedPriceTourIds = cartItems
            .Where(item => activeDiscounts.Any(discount => discount.Includes(item.EntityId)))
            .Select(item => item.EntityId)
            .ToHashSet();
        var items = PricedToday(cartItems, activeDiscounts);

        var couponDiscount = ApplyCoupon(coupon, items, products, reducedPriceTourIds, now);

        var totalPrice = items.Sum(item => item.Price) - (couponDiscount?.Amount ?? 0);
        var giftCardDiscount = 0;
        if (giftCard is null || totalPrice == 0)
        {
            wallet.Purchase(items, couponDiscount);
        }
        else
        {
            giftCard.Use(cart.BuyerId, now);
            giftCardDiscount = giftCard.DiscountOn(totalPrice);
            wallet.Purchase(items, couponDiscount, giftCard.Id, giftCardDiscount);
        }

        return Tokens(cart.BuyerId, items, giftCardDiscount, reducedPriceTourIds, couponDiscount);
    }

    // The coupon discounts one tour at its price of the day. A tour bought with a coupon is a
    // reduced-price purchase, like one bought at a discount.
    private static CouponDiscount? ApplyCoupon(
        Coupon? coupon,
        IReadOnlyList<OrderItem> items,
        IReadOnlyList<Product> products,
        HashSet<Guid> reducedPriceTourIds,
        DateTime now)
    {
        if (coupon is null)
        {
            return null;
        }

        coupon.EnsureValidOn(DateOnly.FromDateTime(now));
        var couponDiscount = coupon.DiscountOn(items, products, []);
        reducedPriceTourIds.Add(couponDiscount.EntityId);
        return couponDiscount;
    }

    // The gift card pays the items in cart order until its discount is used up, so each purchase
    // knows how much of its price came from the wallet, which is what a refund returns. A tour bought
    // at a discount or with a coupon is recorded as a reduced-price purchase, which cannot be refunded.
    // The tour the coupon discounted also records the coupon code and the discount.
    private static List<TourPurchaseToken> Tokens(
        Guid buyerId,
        IReadOnlyList<OrderItem> items,
        int giftCardDiscount,
        IReadOnlySet<Guid> reducedPriceTourIds,
        CouponDiscount? couponDiscount)
    {
        var tokens = new List<TourPurchaseToken>();
        var remaining = giftCardDiscount;
        foreach (var item in items)
        {
            var isCouponTour = couponDiscount is not null && couponDiscount.EntityId == item.EntityId;
            var priceAfterCoupon = isCouponTour ? item.Price - couponDiscount!.Amount : item.Price;
            var giftCardAmount = Math.Min(priceAfterCoupon, remaining);
            remaining -= giftCardAmount;
            tokens.Add(TourPurchaseToken.FromCart(
                buyerId,
                item.EntityId,
                item.Name,
                item.Price,
                giftCardAmount,
                reducedPriceTourIds.Contains(item.EntityId),
                isCouponTour ? couponDiscount : null));
        }
        return tokens;
    }

    // The items at the prices of the day. The purchase and the price previews before it both use this,
    // so a preview shows what the purchase will charge.
    public List<OrderItem> PricedToday(IReadOnlyList<OrderItem> items, IReadOnlyList<Discount> activeDiscounts)
    {
        return items.Select(item => PricedToday(item, activeDiscounts)).ToList();
    }

    private static OrderItem PricedToday(OrderItem item, IReadOnlyList<Discount> activeDiscounts)
    {
        var discount = activeDiscounts.FirstOrDefault(discount => discount.Includes(item.EntityId));

        return discount is null ? item : new OrderItem(item.EntityId, item.Name, discount.Apply(item.Price));
    }
}
