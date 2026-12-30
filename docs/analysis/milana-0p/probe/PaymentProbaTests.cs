using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Payment.Application.GiftCardGifting;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Payment.Tests.Integration;

public class ProbaTests : BaseIntegrationTest
{
    private readonly ITestOutputHelper _out;
    public ProbaTests(PaymentApiFactory factory, ITestOutputHelper output) : base(factory) { _out = output; }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)]
    public async Task Wallet_race(int run)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int before;
        using (var c = Factory.CreateContext<PaymentDbContext>()) before = c.Wallets.Single(w => w.UserId == WellKnownUsers.Explorer).Balance();
        var dto = new PurchaseGiftCardDto("second-explorer@test.com", before, "x");
        var r = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.PostAsJsonAsync("/api/payment/gift-cards", dto)));
        using var a = Factory.CreateContext<PaymentDbContext>();
        var after = a.Wallets.Single(w => w.UserId == WellKnownUsers.Explorer).Balance();
        _out.WriteLine($"PROBA wallet run={run} before={before} after={after} ok={r.Count(x => x.StatusCode == HttpStatusCode.OK)}/5");
    }

    [Fact]
    public async Task Gift_card_used_twice()
    {
        var id = GiftCardSeed.SecondExplorerToWealthyBuyer.Id;
        using var one = Factory.CreateContext<PaymentDbContext>();
        using var two = Factory.CreateContext<PaymentDbContext>();
        var a = one.GiftCards.Single(c => c.Id == id);
        var b = two.GiftCards.Single(c => c.Id == id);
        a.Use(WalletSeed.WealthyBuyer, DateTime.UtcNow);
        b.Use(WalletSeed.WealthyBuyer, DateTime.UtcNow);
        await one.SaveChangesAsync();
        await two.SaveChangesAsync();
        _out.WriteLine("PROBA giftcard both saves succeeded");
    }

    [Fact]
    public async Task View_then_refund()
    {
        var client = Factory.CreateClientFor(WalletSeed.WealthyBuyer, "explorer");
        var tour = TourPurchaseTokenSeed.WealthyBuyersSkadarlija.TourId;
        async Task<int> Points() => (await client.GetFromJsonAsync<JsonElement>($"/api/exploration/tours/{tour}")).GetProperty("keyPoints").GetArrayLength();
        var owned = await Points();
        var refund = await client.PostAsync($"/api/payment/purchases/tours/{tour}/refund", null);
        _out.WriteLine($"PROBA refund keyPointsWhileOwned={owned} refund={(int)refund.StatusCode} keyPointsAfter={await Points()}");
    }
}
