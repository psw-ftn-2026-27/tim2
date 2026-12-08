using Payment.Domain.GiftCards;
using Payment.Domain.TourPurchaseTokens;
using Payment.Domain.Wallets;

namespace Payment.Domain.ShoppingCarts;

public sealed class CartCheckout
{
    public List<TourPurchaseToken> Checkout(ShoppingCart cart, Wallet wallet, IReadOnlyCollection<Guid> publishedTourIds, GiftCard? giftCard, DateTime now)
    {
        var totalPrice = cart.TotalPrice();
        var items = cart.Checkout(publishedTourIds);
        if (giftCard is null || totalPrice == 0)
        {
            wallet.Purchase(items);
            return items
                .Select(item => new TourPurchaseToken(cart.BuyerId, item.EntityId, item.Name, item.Price))
                .ToList();
        }

        giftCard.Use(cart.BuyerId, now);
        var discount = giftCard.DiscountOn(totalPrice);
        wallet.Purchase(items, giftCard.Id, discount);
        return PaidWithGiftCard(cart.BuyerId, items, discount);
    }

    // The gift card pays the items in cart order until its discount is used up, so each purchase
    // knows how much of its price came from the wallet, which is what a refund returns.
    private static List<TourPurchaseToken> PaidWithGiftCard(Guid buyerId, IReadOnlyList<OrderItem> items, int discount)
    {
        var tokens = new List<TourPurchaseToken>();
        var remaining = discount;
        foreach (var item in items)
        {
            var giftCardAmount = Math.Min(item.Price, remaining);
            remaining -= giftCardAmount;
            tokens.Add(TourPurchaseToken.PaidWithGiftCard(buyerId, item.EntityId, item.Name, item.Price, giftCardAmount));
        }
        return tokens;
    }
}
