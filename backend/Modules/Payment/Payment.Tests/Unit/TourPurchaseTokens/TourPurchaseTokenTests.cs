using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.TourPurchaseTokens;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.TourPurchaseTokens;

public class TourPurchaseTokenTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(TourPurchaseToken.RefundDays)]
    public void Tour_that_is_not_started_is_refunded_within_the_refund_days_and_the_refund_time_is_kept(int daysAfterPurchase)
    {
        var token = CreateToken();
        var now = token.PurchasedAt.AddDays(daysAfterPurchase);

        token.Refund(false, now);

        token.RefundedAt.Should().Be(now);
    }

    // A 1000 EC tour, 100 EC of it paid with a gift card, with a 200 EC coupon: it cost the buyer 800 EC.
    [Fact]
    public void Price_after_the_coupon_keeps_the_part_paid_with_a_gift_card()
    {
        var tourId = Guid.NewGuid();
        var token = TourPurchaseToken.FromCart(WellKnownUsers.Explorer, tourId, "Tura", 1000, 100, true, new CouponDiscount("ZIMA", tourId, "Tura", 200));

        var price = token.PriceAfterCoupon();

        price.Should().Be(800);
    }

    [Fact]
    public void Refund_after_the_refund_days_is_rejected()
    {
        var token = CreateToken();

        var refund = () => token.Refund(false, token.RefundDeadline().AddSeconds(1));

        refund.Should().Throw<DomainException>();
    }

    [Fact]
    public void Refund_of_a_started_tour_is_rejected()
    {
        var token = CreateToken();

        var refund = () => token.Refund(true, token.PurchasedAt.AddDays(1));

        refund.Should().Throw<DomainException>();
    }

    [Fact]
    public void Refund_of_an_already_refunded_purchase_is_rejected()
    {
        var token = CreateToken();
        token.Refund(false, token.PurchasedAt.AddDays(1));

        var refund = () => token.Refund(false, token.PurchasedAt.AddDays(2));

        refund.Should().Throw<DomainException>();
    }

    [Fact]
    public void Refund_of_a_tour_bought_at_a_reduced_price_is_rejected()
    {
        var token = TourPurchaseToken.AtReducedPrice(WellKnownUsers.Explorer, Guid.NewGuid(), "Kalemegdan", 100);

        var refund = () => token.Refund(false, token.PurchasedAt.AddDays(1));

        refund.Should().Throw<DomainException>();
    }

    private static TourPurchaseToken CreateToken()
    {
        return new TourPurchaseToken(WellKnownUsers.Explorer, Guid.NewGuid(), "Kalemegdan", 100);
    }
}
