using FluentAssertions;
using Payment.Domain.Discounts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Discounts;

public class DiscountPeriodTests
{
    private static readonly DateOnly Today = new(2026, 5, 10);
    private static readonly DateOnly Tomorrow = Today.AddDays(1);

    [Fact]
    public void Period_starting_in_the_past_is_rejected()
    {
        var create = () => new DiscountPeriod(Today.AddDays(-1), Tomorrow, Today);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_starting_today_is_accepted()
    {
        var period = new DiscountPeriod(Today, Tomorrow, Today);

        period.StartsOn.Should().Be(Today);
    }

    [Fact]
    public void Period_ending_before_it_starts_is_rejected()
    {
        var create = () => new DiscountPeriod(Tomorrow.AddDays(3), Tomorrow, Today);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_longer_than_two_weeks_is_rejected()
    {
        var create = () => new DiscountPeriod(Tomorrow, Tomorrow.AddDays(14), Today);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_of_exactly_two_weeks_is_accepted()
    {
        var period = new DiscountPeriod(Tomorrow, Tomorrow.AddDays(13), Today);

        period.EndsOn.Should().Be(Tomorrow.AddDays(13));
    }

    [Theory]
    [InlineData(5, 8, true)]
    [InlineData(6, 8, false)]
    [InlineData(-3, 0, true)]
    [InlineData(-3, -1, false)]
    [InlineData(2, 3, true)]
    public void Periods_intersect_when_they_share_at_least_one_day(int otherStartOffset, int otherEndOffset, bool expected)
    {
        var period = new DiscountPeriod(Tomorrow, Tomorrow.AddDays(5), Today);
        var other = new DiscountPeriod(Tomorrow.AddDays(otherStartOffset), Tomorrow.AddDays(otherEndOffset), Today.AddDays(-5));

        period.Intersects(other).Should().Be(expected);
    }

    [Fact]
    public void Period_lasts_from_its_first_to_its_last_day_both_included()
    {
        var period = new DiscountPeriod(Tomorrow, Tomorrow.AddDays(6), Today);

        period.DurationDays().Should().Be(7);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Period_contains_its_days_and_no_others(int daysFromStart, bool expected)
    {
        var period = new DiscountPeriod(Tomorrow, Tomorrow.AddDays(5), Today);

        period.Contains(Tomorrow.AddDays(daysFromStart)).Should().Be(expected);
    }

    [Fact]
    public void Days_before_a_period_are_as_many_as_it_lasts_and_end_the_day_before_it_starts()
    {
        var period = new DiscountPeriod(Tomorrow, Tomorrow.AddDays(6), Today);

        var before = period.DaysBefore();

        before.Should().Be(new DiscountPeriod(Tomorrow.AddDays(-7), Today, Today.AddDays(-7)));
    }

    [Fact]
    public void Period_ended_early_has_its_last_day_before_the_day_it_was_ended()
    {
        var period = new DiscountPeriod(Today, Today.AddDays(10), Today);

        var applied = period.EndedEarlyOn(Today.AddDays(3));

        applied.EndsOn.Should().Be(Today.AddDays(2));
    }
}
