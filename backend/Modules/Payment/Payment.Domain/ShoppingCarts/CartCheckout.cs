using Payment.Domain.Discounts;
using Payment.Domain.GiftCards;
using Payment.Domain.TourPurchaseTokens;
using Payment.Domain.Wallets;

namespace Payment.Domain.ShoppingCarts;

public sealed class CartCheckout
{
    // The items are bought at the prices of the day: a discount that applies today cuts the price of
    // its tour, so the wallet is charged, the gift card applied and the purchase recorded with what
    // was really paid, not with the price the tour had when it was put in the cart.
    public List<TourPurchaseToken> Checkout(ShoppingCart cart, Wallet wallet, IReadOnlyCollection<Guid> publishedTourIds, IReadOnlyList<Discount> activeDiscounts, GiftCard? giftCard, DateTime now)
    {
        var cartItems = cart.Checkout(publishedTourIds);
        var discountedTourIds = cartItems
            .Where(item => activeDiscounts.Any(discount => discount.Includes(item.EntityId)))
            .Select(item => item.EntityId)
            .ToHashSet();
        var items = cartItems.Select(item => PricedToday(item, activeDiscounts)).ToList();
        var totalPrice = items.Sum(item => item.Price);
        var giftCardDiscount = 0;
        if (giftCard is null || totalPrice == 0)
        {
            wallet.Purchase(items);
        }
        else
        {
            giftCard.Use(cart.BuyerId, now);
            giftCardDiscount = giftCard.DiscountOn(totalPrice);
            wallet.Purchase(items, giftCard.Id, giftCardDiscount);
        }

        return Tokens(cart.BuyerId, items, giftCardDiscount, discountedTourIds);
    }

    // The gift card pays the items in cart order until its discount is used up, so each purchase
    // knows how much of its price came from the wallet, which is what a refund returns. A tour bought
    // at a discount is recorded as a reduced-price purchase, which cannot be refunded.
    private static List<TourPurchaseToken> Tokens(Guid buyerId, IReadOnlyList<OrderItem> items, int giftCardDiscount, IReadOnlySet<Guid> discountedTourIds)
    {
        var tokens = new List<TourPurchaseToken>();
        var remaining = giftCardDiscount;
        foreach (var item in items)
        {
            var giftCardAmount = Math.Min(item.Price, remaining);
            remaining -= giftCardAmount;
            tokens.Add(TourPurchaseToken.FromCart(buyerId, item.EntityId, item.Name, item.Price, giftCardAmount, discountedTourIds.Contains(item.EntityId)));
        }
        return tokens;
    }

    private static OrderItem PricedToday(OrderItem item, IReadOnlyList<Discount> activeDiscounts)
    {
        var discount = activeDiscounts.FirstOrDefault(discount => discount.Includes(item.EntityId));

        return discount is null ? item : new OrderItem(item.EntityId, item.Name, discount.Apply(item.Price));
    }
}
