using FluentAssertions;
using Payment.Domain.SalesAnalytics;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.SalesAnalytics;

public class PriceRangeTests
{
    [Fact]
    public void Range_starting_below_zero_is_rejected()
    {
        var create = () => new PriceRange(-1, 100);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Range_ending_below_its_start_is_rejected()
    {
        var create = () => new PriceRange(100, 99);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(500, true)]
    [InlineData(99, false)]
    [InlineData(501, false)]
    public void Range_contains_the_prices_between_its_ends_including_both(int price, bool contained)
    {
        var range = new PriceRange(100, 500);

        var contains = range.Contains(price);

        contains.Should().Be(contained);
    }
}
