using System.Net;
using FluentAssertions;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PurchaseRefunding;

public class PurchaseRefundingCommandTests : BaseIntegrationTest
{
    public PurchaseRefundingCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Refunding_a_purchase_marks_it_refunded_and_returns_its_price_to_the_wallet_as_a_refund()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var token = TourPurchaseTokenSeed.WealthyBuyersSkadarlija;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance();
        }

        var response = await client.PostAsync($"/api/payment/purchases/tours/{token.TourId}/refund", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.TourPurchaseTokens.Single(stored => stored.Id == token.Id).RefundedAt.Should().NotBeNull();
        var wallet = assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer);
        wallet.Balance().Should().Be(balance + token.PaidPrice());
        wallet.Transactions.Should().ContainSingle(transaction => transaction.IsRefund && transaction.EntityId == token.TourId)
            .Which.Amount.Should().Be(token.PaidPrice());
    }

    // Whichever request saves second is turned away: by the concurrency check (409) if both loaded
    // the purchase before either saved, otherwise because the purchase is already refunded (404).
    // Which of the two happens depends on timing, so this test guards the outcome, a single payout,
    // and not the concurrency token itself; ExceptionHandlingMiddlewareTests covers the 409.
    [Fact]
    public async Task Two_simultaneous_refunds_of_a_purchase_return_its_price_to_the_wallet_once()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var token = TourPurchaseTokenSeed.WealthyBuyersSkadarlija;
        int balance;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            balance = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Balance();
        }

        var responses = await Task.WhenAll(
            client.PostAsync($"/api/payment/purchases/tours/{token.TourId}/refund", null),
            client.PostAsync($"/api/payment/purchases/tours/{token.TourId}/refund", null));

        responses.Select(response => response.StatusCode).Should().ContainSingle(status => status == HttpStatusCode.NoContent)
            .And.ContainSingle(status => status == HttpStatusCode.Conflict || status == HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        var wallet = assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer);
        wallet.Balance().Should().Be(balance + token.PaidPrice());
        wallet.Transactions.Should().ContainSingle(transaction => transaction.IsRefund && transaction.EntityId == token.TourId);
    }

    [Fact]
    public async Task Refunding_a_tour_the_explorer_has_not_purchased_is_rejected_and_the_wallet_stays_the_same()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var othersToken = TourPurchaseTokenSeed.BuyerOfArchivedToursAvala;
        int transactionCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            transactionCount = arrangeContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Transactions.Count;
        }

        var response = await client.PostAsync($"/api/payment/purchases/tours/{othersToken.TourId}/refund", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.Wallets.Single(wallet => wallet.UserId == WalletSeed.WealthyBuyer).Transactions.Should().HaveCount(transactionCount);
        assertContext.TourPurchaseTokens.Single(stored => stored.Id == othersToken.Id).RefundedAt.Should().BeNull();
    }

    [Fact]
    public async Task Refunding_a_tour_the_explorer_has_started_is_rejected_and_the_purchase_and_the_wallet_stay_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var token = TourPurchaseTokenSeed.ThirdExplorersStartedKalemegdan;
        int transactionCount;
        using (var arrangeContext = Factory.CreateContext<PaymentDbContext>())
        {
            transactionCount = arrangeContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.ThirdExplorer).Transactions.Count;
        }

        var response = await client.PostAsync($"/api/payment/purchases/tours/{token.TourId}/refund", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<PaymentDbContext>();
        assertContext.TourPurchaseTokens.Single(stored => stored.Id == token.Id).RefundedAt.Should().BeNull();
        assertContext.Wallets.Single(wallet => wallet.UserId == WellKnownUsers.ThirdExplorer).Transactions.Should().HaveCount(transactionCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_refund_a_purchase()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/payment/purchases/tours/{TourPurchaseTokenSeed.WealthyBuyersSkadarlija.TourId}/refund", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_refund_a_purchase()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/payment/purchases/tours/{TourPurchaseTokenSeed.WealthyBuyersSkadarlija.TourId}/refund", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
