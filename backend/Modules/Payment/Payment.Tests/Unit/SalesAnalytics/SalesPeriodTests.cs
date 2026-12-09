using FluentAssertions;
using Payment.Domain.SalesAnalytics;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.SalesAnalytics;

public class SalesPeriodTests
{
    private static readonly DateOnly Day = new(2026, 5, 10);

    [Fact]
    public void Period_ending_before_it_starts_is_rejected()
    {
        var create = () => new SalesPeriod(Day, Day.AddDays(-1));

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_of_the_longest_allowed_span_is_accepted_and_one_day_longer_is_rejected()
    {
        var longest = () => new SalesPeriod(Day, Day.AddDays(SalesPeriod.MaxDays - 1));
        var tooLong = () => new SalesPeriod(Day, Day.AddDays(SalesPeriod.MaxDays));

        longest.Should().NotThrow();
        tooLong.Should().Throw<DomainException>();
    }

    [Fact]
    public void Period_lists_each_of_its_days_once_with_both_ends_included()
    {
        var period = new SalesPeriod(Day, Day.AddDays(2));

        var days = period.Days();

        days.Should().Equal(Day, Day.AddDays(1), Day.AddDays(2));
    }

    [Fact]
    public void Period_runs_from_midnight_of_its_first_day_to_midnight_after_its_last()
    {
        var period = new SalesPeriod(Day, Day);

        var span = (period.Start(), period.End());

        span.Should().Be((new DateTime(2026, 5, 10, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 5, 11, 0, 0, 0, DateTimeKind.Utc)));
    }
}
