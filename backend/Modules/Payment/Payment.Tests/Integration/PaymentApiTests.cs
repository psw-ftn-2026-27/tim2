using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Payment.Contracts;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration;

public sealed class PaymentApiTests : BaseIntegrationTest
{
    public PaymentApiTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Buyer_holding_a_purchase_token_for_the_tour_has_purchased_it()
    {
        var token = TourPurchaseTokenSeed.WealthyBuyersKalemegdan;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var hasPurchased = await paymentApi.HasPurchasedAsync(token.BuyerId, token.TourId);

        hasPurchased.Should().BeTrue();
    }

    [Fact]
    public async Task Buyer_has_not_purchased_a_tour_they_have_refunded()
    {
        var refundedToken = TourPurchaseTokenSeed.ThirdExplorersRefundedMountain;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var hasPurchased = await paymentApi.HasPurchasedAsync(refundedToken.BuyerId, refundedToken.TourId);

        hasPurchased.Should().BeFalse();
    }

    [Fact]
    public async Task Buyer_has_not_purchased_a_tour_bought_by_another_buyer()
    {
        var othersToken = TourPurchaseTokenSeed.WealthyBuyersKalemegdan;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var hasPurchased = await paymentApi.HasPurchasedAsync(WalletSeed.BuyerOfArchivedTour, othersToken.TourId);

        hasPurchased.Should().BeFalse();
    }

    [Fact]
    public async Task Tour_on_an_active_discount_is_reported_with_its_percent_and_the_price_after_it()
    {
        var tour = TourSeed.PublishedExpensiveMountain;
        var discount = DiscountSeed.SecondExplorerActiveMountain;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var discounts = await paymentApi.GetActiveDiscountsAsync([new ProductPrice(tour.Id, tour.Price)]);

        discounts.Should().BeEquivalentTo(new[] { new ProductDiscount(tour.Id, discount.Percent, discount.Apply(tour.Price)) });
    }

    [Fact]
    public async Task Tour_whose_discount_is_only_scheduled_and_tour_without_a_discount_are_not_reported()
    {
        var scheduled = TourSeed.PublishedVineyards;
        var undiscounted = TourSeed.PublishedModeratelyPricedFortress;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var discounts = await paymentApi.GetActiveDiscountsAsync([new ProductPrice(scheduled.Id, scheduled.Price), new ProductPrice(undiscounted.Id, undiscounted.Price)]);

        discounts.Should().BeEmpty();
    }
}
