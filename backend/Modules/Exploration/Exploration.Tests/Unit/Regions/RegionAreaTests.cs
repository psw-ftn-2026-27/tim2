using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.Regions;

public class RegionAreaTests
{
    [Theory]
    [InlineData(0.99)]
    [InlineData(20.01)]
    [InlineData(double.NaN)]
    public void Area_with_a_radius_outside_the_allowed_range_is_rejected(double radiusKm)
    {
        var creation = () => new RegionArea(new Location(44.8176, 20.4569), radiusKm);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void Area_with_a_radius_on_the_edge_of_the_allowed_range_is_accepted(double radiusKm)
    {
        var area = new RegionArea(new Location(44.8176, 20.4569), radiusKm);

        area.RadiusKm.Should().Be(radiusKm);
    }
}
