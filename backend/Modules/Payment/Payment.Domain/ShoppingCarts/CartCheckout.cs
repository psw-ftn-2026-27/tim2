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
        }
        else
        {
            giftCard.Use(cart.BuyerId, now);
            wallet.Purchase(items, giftCard.Id, giftCard.DiscountOn(totalPrice));
        }

        return items
            .Select(item => new TourPurchaseToken(cart.BuyerId, item.EntityId, item.Name, item.Price, isReducedPrice: false))
            .ToList();
    }
}
