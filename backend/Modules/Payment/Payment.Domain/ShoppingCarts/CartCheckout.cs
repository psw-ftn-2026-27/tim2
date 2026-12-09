using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.TourPurchaseTokens;
using Payment.Domain.Wallets;

namespace Payment.Domain.ShoppingCarts;

public sealed class CartCheckout
{
    // The coupon discounts one tour; the gift card then discounts the price already lowered by the coupon.
    public List<TourPurchaseToken> Checkout(
        ShoppingCart cart,
        Wallet wallet,
        IReadOnlyCollection<Guid> publishedTourIds,
        GiftCard? giftCard,
        Coupon? coupon,
        IReadOnlyList<Product> products,
        DateTime now)
    {
        CouponDiscount? couponDiscount = null;
        if (coupon is not null)
        {
            coupon.EnsureValidOn(DateOnly.FromDateTime(now));
            couponDiscount = coupon.DiscountOn(cart.Items, products, []);
        }

        var totalPrice = cart.TotalPrice() - (couponDiscount?.Amount ?? 0);
        var items = cart.Checkout(publishedTourIds);
        if (giftCard is null || totalPrice == 0)
        {
            wallet.Purchase(items, couponDiscount);
        }
        else
        {
            giftCard.Use(cart.BuyerId, now);
            wallet.Purchase(items, couponDiscount, giftCard.Id, giftCard.DiscountOn(totalPrice));
        }

        return items
            .Select(item => couponDiscount is not null && couponDiscount.EntityId == item.EntityId
                ? new TourPurchaseToken(cart.BuyerId, item.EntityId, item.Name, item.Price, coupon!.Code, couponDiscount.Amount)
                : new TourPurchaseToken(cart.BuyerId, item.EntityId, item.Name, item.Price))
            .ToList();
    }
}
