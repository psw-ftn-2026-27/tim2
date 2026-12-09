using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.Discounts;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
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

        var tokens = new CartCheckout().Checkout(cart, wallet, [product.EntityId], [], giftCard, null, [product], now);

        tokens.Should().ContainSingle(token => token.TourId == product.EntityId);
        giftCard.CurrentStatus(now).Should().Be(GiftCardStatus.Valid);
        wallet.Transactions.Should().NotContain(transaction => transaction.EntityId == giftCard.Id);
    }

    [Fact]
    public void Gift_card_discounts_the_price_already_lowered_by_the_coupon()
    {
        var now = DateTime.UtcNow;
        var product = new Product(Guid.NewGuid(), "Tura", WellKnownUsers.SecondExplorer, 100);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(product, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        var coupon = new Coupon(WellKnownUsers.SecondExplorer, null, null, 50, DateOnly.FromDateTime(now).AddDays(1), now);
        var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 80, "Poklon", now);

        new CartCheckout().Checkout(cart, wallet, [product.EntityId], [], giftCard, coupon, [product], now);

        wallet.Transactions.Should().ContainSingle(transaction => transaction.EntityId == giftCard.Id)
            .Which.Amount.Should().Be(50);
        wallet.Balance().Should().Be(0);
    }

    [Fact]
    public void Coupon_discounts_the_price_already_lowered_by_the_discount()
    {
        var now = DateTime.UtcNow;
        var mountain = new Product(Guid.NewGuid(), "Uspon na Crveni čot", WellKnownUsers.SecondExplorer, 3000);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(mountain, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 5000);
        var coupon = new Coupon(WellKnownUsers.SecondExplorer, null, null, 10, DateOnly.FromDateTime(now).AddDays(1), now);

        var tokens = new CartCheckout().Checkout(cart, wallet, [mountain.EntityId], [ActiveDiscount(mountain, 25)], null, coupon, [mountain], now);

        var token = tokens.Single();
        token.Price.Should().Be(2250);
        token.CouponDiscount.Should().Be(225);
        wallet.Balance().Should().Be(5000 - 2025);
    }

    [Fact]
    public void Tour_bought_with_a_coupon_is_recorded_as_a_reduced_price_purchase_which_cannot_be_refunded()
    {
        var now = DateTime.UtcNow;
        var mountain = new Product(Guid.NewGuid(), "Uspon na Crveni čot", WellKnownUsers.SecondExplorer, 3000);
        var gallery = new Product(Guid.NewGuid(), "Obilazak galerija", WellKnownUsers.ThirdExplorer, 500);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(mountain, false);
        cart.AddItem(gallery, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 5000);
        var coupon = new Coupon(WellKnownUsers.SecondExplorer, null, null, 10, DateOnly.FromDateTime(now).AddDays(1), now);

        var tokens = new CartCheckout().Checkout(cart, wallet, [mountain.EntityId, gallery.EntityId], [], null, coupon, [mountain, gallery], now);

        var withCoupon = tokens.Single(token => token.TourId == mountain.EntityId);
        withCoupon.IsReducedPrice.Should().BeTrue();
        withCoupon.Invoking(token => token.Refund(false, now)).Should().Throw<DomainException>();
        tokens.Single(token => token.TourId == gallery.EntityId).IsReducedPrice.Should().BeFalse();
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

        var tokens = new CartCheckout().Checkout(cart, wallet, [first.EntityId, second.EntityId], [], giftCard, null, [], DateTime.UtcNow);

        tokens.Single(token => token.TourId == first.EntityId).GiftCardAmount.Should().Be(60);
        tokens.Single(token => token.TourId == second.EntityId).GiftCardAmount.Should().Be(20);
    }

    [Fact]
    public void Tour_bought_at_a_discount_is_recorded_as_a_reduced_price_purchase_which_cannot_be_refunded()
    {
        var mountain = new Product(Guid.NewGuid(), "Uspon na Crveni čot", WellKnownUsers.SecondExplorer, 3000);
        var gallery = new Product(Guid.NewGuid(), "Obilazak galerija", WellKnownUsers.SecondExplorer, 500);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(mountain, false);
        cart.AddItem(gallery, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 5000);

        var tokens = new CartCheckout().Checkout(cart, wallet, [mountain.EntityId, gallery.EntityId], [ActiveDiscount(mountain, 25)], null, null, [], DateTime.UtcNow);

        var discounted = tokens.Single(token => token.TourId == mountain.EntityId);
        discounted.IsReducedPrice.Should().BeTrue();
        discounted.Invoking(token => token.Refund(false, DateTime.UtcNow)).Should().Throw<DomainException>();
        tokens.Single(token => token.TourId == gallery.EntityId).IsReducedPrice.Should().BeFalse();
    }

    [Fact]
    public void Tour_on_an_active_discount_is_charged_and_recorded_at_its_discounted_price_while_the_others_keep_theirs()
    {
        var mountain = new Product(Guid.NewGuid(), "Uspon na Crveni čot", WellKnownUsers.SecondExplorer, 3000);
        var gallery = new Product(Guid.NewGuid(), "Obilazak galerija", WellKnownUsers.SecondExplorer, 500);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(mountain, false);
        cart.AddItem(gallery, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 5000);
        var discount = ActiveDiscount(mountain, 25);

        var tokens = new CartCheckout().Checkout(cart, wallet, [mountain.EntityId, gallery.EntityId], [discount], null, null, [], DateTime.UtcNow);

        tokens.Select(token => (token.TourId, token.Price)).Should()
            .BeEquivalentTo(new[] { (mountain.EntityId, discount.Apply(mountain.Price)), (gallery.EntityId, gallery.Price) });
        wallet.Balance().Should().Be(5000 - discount.Apply(mountain.Price) - gallery.Price);
    }

    [Fact]
    public void Gift_card_covers_the_discounted_price_and_not_the_price_before_the_discount()
    {
        var fortress = new Product(Guid.NewGuid(), "Podzemlje tvrđave", WellKnownUsers.SecondExplorer, GiftCard.MaxAmount);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(fortress, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, fortress.Price, "Za tvrdjavu", DateTime.UtcNow);
        var discount = ActiveDiscount(fortress, 25);

        new CartCheckout().Checkout(cart, wallet, [fortress.EntityId], [discount], giftCard, null, [], DateTime.UtcNow);

        wallet.Balance().Should().Be(0);
        wallet.Transactions.Should().ContainSingle(transaction => transaction.EntityId == giftCard.Id)
            .Which.Amount.Should().Be(discount.Apply(fortress.Price));
    }

    private static Discount ActiveDiscount(Product product, int percent)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return new Discount(product.OwnerId, [new DiscountedProduct(product.EntityId, product.OwnerId)], percent, new DiscountPeriod(today, today.AddDays(3), today));
    }
}
