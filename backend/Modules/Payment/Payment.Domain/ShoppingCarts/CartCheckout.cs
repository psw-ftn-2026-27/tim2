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
        var items = cart.Checkout(publishedTourIds)
            .Select(item => PricedToday(item, activeDiscounts))
            .ToList();
        var totalPrice = items.Sum(item => item.Price);
        if (giftCard is null || totalPrice == 0)
        {
            wallet.Purchase(items);
        }
        else
        {
            giftCard.Use(cart.BuyerId, now);
            wallet.Purchase(items, giftCard.Id, giftCard.DiscountOn(totalPrice));
        }

        return items
            .Select(item => new TourPurchaseToken(cart.BuyerId, item.EntityId, item.Name, item.Price))
            .ToList();
    }

    private static OrderItem PricedToday(OrderItem item, IReadOnlyList<Discount> activeDiscounts)
    {
        var discount = activeDiscounts.FirstOrDefault(discount => discount.Includes(item.EntityId));

        return discount is null ? item : new OrderItem(item.EntityId, item.Name, discount.Apply(item.Price));
    }
}
