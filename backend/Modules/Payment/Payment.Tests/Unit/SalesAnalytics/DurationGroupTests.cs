using FluentAssertions;
using Payment.Domain.SalesAnalytics;
using Xunit;

namespace Payment.Tests.Unit.SalesAnalytics;

public class DurationGroupTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(59, 0)]
    [InlineData(60, 60)]
    [InlineData(119, 60)]
    [InlineData(120, 120)]
    [InlineData(239, 120)]
    [InlineData(240, 240)]
    [InlineData(1000, 240)]
    public void Tour_belongs_to_the_group_its_duration_falls_in_with_the_upper_end_excluded(int minutes, int groupStart)
    {
        var group = DurationGroup.For(minutes);

        group.MinMinutes.Should().Be(groupStart);
    }
}
