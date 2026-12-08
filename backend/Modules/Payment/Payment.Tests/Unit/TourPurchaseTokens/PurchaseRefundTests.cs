using FluentAssertions;
using Payment.Domain.TourPurchaseTokens;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.TourPurchaseTokens;

public class PurchaseRefundTests
{
    [Fact]
    public void Refund_returns_the_paid_price_to_the_wallet_as_a_refund_transaction()
    {
        var token = new TourPurchaseToken(WellKnownUsers.Explorer, Guid.NewGuid(), "Kalemegdan", 100);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        var balanceBefore = wallet.Balance();

        new PurchaseRefund().Refund(token, wallet, false, token.PurchasedAt.AddDays(1));

        wallet.Balance().Should().Be(balanceBefore + token.Price);
        wallet.Transactions.Should().ContainSingle(transaction =>
            transaction.IsRefund && transaction.EntityId == token.TourId && transaction.Amount == token.Price);
    }

    [Fact]
    public void Refund_of_a_purchase_paid_partly_with_a_gift_card_returns_only_what_the_wallet_paid()
    {
        var token = TourPurchaseToken.PaidWithGiftCard(WellKnownUsers.Explorer, Guid.NewGuid(), "Kalemegdan", 100, 70);
        var wallet = new Wallet(WellKnownUsers.Explorer);
        var balanceBefore = wallet.Balance();

        new PurchaseRefund().Refund(token, wallet, false, token.PurchasedAt.AddDays(1));

        wallet.Balance().Should().Be(balanceBefore + 30);
    }

    [Fact]
    public void Rejected_refund_leaves_the_wallet_unchanged()
    {
        var token = new TourPurchaseToken(WellKnownUsers.Explorer, Guid.NewGuid(), "Kalemegdan", 100);
        var wallet = new Wallet(WellKnownUsers.Explorer);

        var refund = () => new PurchaseRefund().Refund(token, wallet, true, token.PurchasedAt.AddDays(1));

        refund.Should().Throw<DomainException>();
        wallet.Transactions.Should().BeEmpty();
    }
}
