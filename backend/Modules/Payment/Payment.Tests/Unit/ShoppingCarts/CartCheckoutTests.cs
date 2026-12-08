using FluentAssertions;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.ShoppingCarts;

public class CartCheckoutTests
{
    [Fact]
    public void Cart_of_zero_EC_is_bought_without_the_gift_card_which_stays_unused()
    {
        var product = new Product(Guid.NewGuid(), "Besplatna tura", WellKnownUsers.SecondExplorer, 0);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(product, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 50, "Poklon", DateTime.UtcNow);
        var now = DateTime.UtcNow;

        var tokens = new CartCheckout().Checkout(cart, wallet, [product.EntityId], giftCard, now);

        tokens.Should().ContainSingle(token => token.TourId == product.EntityId);
        giftCard.CurrentStatus(now).Should().Be(GiftCardStatus.Valid);
        wallet.Transactions.Should().NotContain(transaction => transaction.EntityId == giftCard.Id);
    }
}
