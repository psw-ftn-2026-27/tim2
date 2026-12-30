using Exploration.Domain.TourLocationSearchRecords;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourLocationSearchRecords;

public class SearchPeriodTests
{
    [Fact]
    public void Search_period_that_ends_before_it_starts_is_rejected()
    {
        var creation = () => new SearchPeriod(new DateOnly(2026, 3, 15), new DateOnly(2026, 3, 14));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Search_period_of_one_day_is_accepted()
    {
        var creation = () => new SearchPeriod(new DateOnly(2026, 3, 15), new DateOnly(2026, 3, 15));

        creation.Should().NotThrow();
    }

    [Fact]
    public void Search_period_ending_the_day_before_the_same_date_a_year_later_is_accepted()
    {
        var creation = () => new SearchPeriod(new DateOnly(2026, 3, 15), new DateOnly(2027, 3, 14));

        creation.Should().NotThrow();
    }

    [Fact]
    public void Search_period_longer_than_one_year_is_rejected()
    {
        var creation = () => new SearchPeriod(new DateOnly(2026, 3, 15), new DateOnly(2027, 3, 15));

        creation.Should().Throw<DomainException>();
    }
}
