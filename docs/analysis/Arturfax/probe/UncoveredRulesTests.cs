using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchaseTokens;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit;

public class UncoveredRulesTests
{
    [Fact]
    public void M03_Cancelling_a_deposit_that_leaves_exactly_zero_EC_is_allowed()
    {
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 100);
        var deposit = wallet.Transactions[0];

        wallet.CancelDeposit(deposit.Id, WellKnownUsers.Administrator, deposit.CreatedAt.AddHours(1));

        wallet.Balance().Should().Be(0);
    }

    [Fact]
    public void M04_Cancelling_a_deposit_that_is_already_spent_is_rejected_and_the_balance_stays_the_same()
    {
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 100);
        var deposit = wallet.Transactions[0];
        wallet.Purchase([new OrderItem(Guid.NewGuid(), "Tura", 60)], null);

        var cancel = () => wallet.CancelDeposit(deposit.Id, WellKnownUsers.Administrator, deposit.CreatedAt.AddHours(1));

        cancel.Should().Throw<DomainException>();
        wallet.Balance().Should().Be(40);
    }

    [Fact]
    public void M08_Gift_card_worth_the_whole_balance_can_be_bought()
    {
        var wallet = new Wallet(WellKnownUsers.Explorer);
        wallet.Deposit(WellKnownUsers.Administrator, 100);

        wallet.PayGiftCard(Guid.NewGuid(), 100);

        wallet.Balance().Should().Be(0);
    }

    [Fact]
    public void M09_Tour_paid_entirely_with_a_gift_card_can_be_refunded_and_the_wallet_gets_nothing()
    {
        var token = TourPurchaseToken.PaidWithGiftCard(WellKnownUsers.Explorer, Guid.NewGuid(), "Kalemegdan", 100, 100);
        var wallet = new Wallet(WellKnownUsers.Explorer);

        new PurchaseRefund().Refund(token, wallet, false, token.PurchasedAt.AddDays(1));

        token.RefundedAt.Should().NotBeNull();
        wallet.Balance().Should().Be(0);
    }

    [Fact]
    public void M15_Gift_card_part_recorded_on_a_tour_is_never_above_its_price_after_the_coupon()
    {
        var now = DateTime.UtcNow;
        var first = new Product(Guid.NewGuid(), "Prva tura", WellKnownUsers.SecondExplorer, 100);
        var second = new Product(Guid.NewGuid(), "Druga tura", WellKnownUsers.ThirdExplorer, 100);
        var cart = new ShoppingCart(WellKnownUsers.Explorer);
        cart.AddItem(first, false);
        cart.AddItem(second, false);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        var coupon = new Coupon(WellKnownUsers.SecondExplorer, null, null, 50, DateOnly.FromDateTime(now).AddDays(1), now);
        var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 150, "Poklon", now);

        var tokens = new CartCheckout().Checkout(cart, wallet, [first.EntityId, second.EntityId], [], giftCard, coupon, [first, second], now);

        tokens.Single(token => token.TourId == first.EntityId).PaidPrice().Should().Be(0);
        tokens.Single(token => token.TourId == second.EntityId).PaidPrice().Should().Be(0);
    }

    [Fact]
    public void M17_Gift_card_is_still_valid_at_the_very_moment_it_expires()
    {
        var giftCard = new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, "Poruka", DateTime.UtcNow);

        giftCard.CurrentStatus(giftCard.ExpiresAt).Should().Be(GiftCardStatus.Valid);
    }

    [Fact]
    public void M20_Gift_card_with_a_message_of_exactly_200_characters_is_created()
    {
        var create = () => new GiftCard(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, 50, new string('a', 200), DateTime.UtcNow);

        create.Should().NotThrow();
    }
}
