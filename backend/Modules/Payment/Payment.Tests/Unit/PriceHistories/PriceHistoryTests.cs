using FluentAssertions;
using Payment.Domain.Discounts;
using Payment.Domain.PriceHistories;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.PriceHistories;

public class PriceHistoryTests
{
    private const int RegularPrice = 1000;

    private static readonly DateOnly Today = new(2026, 5, 10);
    private static readonly DateOnly LongAgo = new(2025, 1, 1);

    [Fact]
    public void History_covers_the_last_ninety_days_and_ends_today()
    {
        var history = new PriceHistory(RegularPrice, LongAgo, [], Today);

        history.Days.Should().HaveCount(90);
        history.Days[^1].Day.Should().Be(Today);
        history.Days.Should().OnlyContain(day => day.Price == RegularPrice);
    }

    [Fact]
    public void History_of_a_recently_published_tour_starts_on_the_day_it_was_published()
    {
        var history = new PriceHistory(RegularPrice, Today.AddDays(-2), [], Today);

        history.Days.Select(day => day.Day).Should().Equal(Today.AddDays(-2), Today.AddDays(-1), Today);
    }

    [Fact]
    public void Price_is_lower_only_on_the_days_of_the_discount()
    {
        var discount = CreateDiscount(20, Today.AddDays(-3), Today.AddDays(-2));

        var history = new PriceHistory(RegularPrice, Today.AddDays(-4), [discount], Today);

        history.Days.Select(day => day.Price).Should().Equal(1000, 800, 800, 1000, 1000);
        history.DiscountedPeriods.Should().Equal(new DiscountedDays(Today.AddDays(-3), Today.AddDays(-2), 20));
    }

    [Fact]
    public void Discount_ended_early_stops_lowering_the_price_on_the_day_it_was_ended()
    {
        var discount = CreateDiscount(20, Today.AddDays(-2), Today.AddDays(5));
        discount.EndEarly(Today);

        var history = new PriceHistory(RegularPrice, Today.AddDays(-2), [discount], Today);

        history.Days.Select(day => day.Price).Should().Equal(800, 800, 1000);
    }

    [Fact]
    public void Running_discount_is_shown_only_until_today()
    {
        var discount = CreateDiscount(20, Today.AddDays(-1), Today.AddDays(5));

        var history = new PriceHistory(RegularPrice, LongAgo, [discount], Today);

        history.DiscountedPeriods.Should().Equal(new DiscountedDays(Today.AddDays(-1), Today, 20));
    }

    [Fact]
    public void Discount_that_has_not_started_is_not_shown()
    {
        var discount = CreateDiscount(20, Today.AddDays(1), Today.AddDays(5));

        var history = new PriceHistory(RegularPrice, LongAgo, [discount], Today);

        history.DiscountedPeriods.Should().BeEmpty();
    }

    private static Discount CreateDiscount(int percent, DateOnly startsOn, DateOnly endsOn)
    {
        var product = new DiscountedProduct(Guid.NewGuid(), WellKnownUsers.Explorer);
        return new Discount(WellKnownUsers.Explorer, [product], percent, new DiscountPeriod(startsOn, endsOn, startsOn));
    }
}
