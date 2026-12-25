using System.Net.Http.Json;
using Payment.Application.GiftCardGifting;
using Payment.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Payment.Tests.Integration;

// Proba: 10 istovremenih kupovina poklon kartice, svaka za celo stanje novčanika.
public class RacePoc : BaseIntegrationTest
{
    private readonly ITestOutputHelper _output;
    public RacePoc(PaymentApiFactory factory, ITestOutputHelper output) : base(factory) { _output = output; }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public async Task Race(int run)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        int before;
        using (var c = Factory.CreateContext<PaymentDbContext>())
            before = c.Wallets.Single(w => w.UserId == WellKnownUsers.Explorer).Balance();
        var dto = new PurchaseGiftCardDto("second-explorer@test.com", before, "poc");
        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => client.PostAsJsonAsync("/api/payment/gift-cards", dto)));
        using var after = Factory.CreateContext<PaymentDbContext>();
        _output.WriteLine($"run {run}: balance before {before}, accepted {responses.Count(r => r.IsSuccessStatusCode)} of 10, balance after {after.Wallets.Single(w => w.UserId == WellKnownUsers.Explorer).Balance()}");
    }
}
