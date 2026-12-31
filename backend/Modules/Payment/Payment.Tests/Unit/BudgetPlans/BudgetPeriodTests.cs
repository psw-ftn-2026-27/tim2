using FluentAssertions;
using Payment.Domain.BudgetPlans;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.BudgetPlans;

public class BudgetPeriodTests
{
    private static readonly DateOnly StartsOn = new(2027, 1, 1);

    [Theory]
    [InlineData(0)]
    [InlineData(BudgetPeriod.MaxDurationDays - 1)]
    public void Period_can_last_from_one_day_up_to_the_longest_duration(int extraDays)
    {
        var period = new BudgetPeriod(StartsOn, StartsOn.AddDays(extraDays));

        period.DurationDays().Should().Be(extraDays + 1);
    }

    [Fact]
    public void Period_longer_than_the_longest_duration_is_rejected()
    {
        var create = () => new BudgetPeriod(StartsOn, StartsOn.AddDays(BudgetPeriod.MaxDurationDays));

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_that_ends_before_it_starts_is_rejected()
    {
        var create = () => new BudgetPeriod(StartsOn, StartsOn.AddDays(-1));

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void Period_includes_both_its_first_and_its_last_day(int daysFromStart, bool expected)
    {
        var period = new BudgetPeriod(StartsOn, StartsOn.AddDays(9));

        var includes = period.Includes(StartsOn.AddDays(daysFromStart));

        includes.Should().Be(expected);
    }
}
