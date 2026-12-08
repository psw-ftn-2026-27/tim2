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

    [Fact]
    public void Gift_card_pays_the_tours_in_cart_order_until_it_is_used_up()
    {
        var first = new Product(Guid.NewGuid(), "Kalemegdan", WellKnownUsers.SecondExplorer, 60);
        var second = new Product(Guid.NewGuid(), "Skadarlija", WellKnownUsers.SecondExplorer, 50);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(first, false);
        cart.AddItem(second, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 100);
        var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 80, "Poklon", DateTime.UtcNow);

        var tokens = new CartCheckout().Checkout(cart, wallet, [first.EntityId, second.EntityId], giftCard, DateTime.UtcNow);

        tokens.Single(token => token.TourId == first.EntityId).GiftCardAmount.Should().Be(60);
        tokens.Single(token => token.TourId == second.EntityId).GiftCardAmount.Should().Be(20);
    }
}
