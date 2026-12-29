using Exploration.Domain.Locations;
using Exploration.Domain.TourLocationSearchRecords;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourLocationSearchRecords;

public class SearchZoneTests
{
    [Theory]
    [InlineData(44.9999999, 20.4569)]
    [InlineData(45.0000001, 20.4569)]
    [InlineData(-33.8688, 151.2093)]
    [InlineData(40.7128, -74.0060)]
    public void Point_lies_within_the_bounds_of_the_zone_it_belongs_to(double latitude, double longitude)
    {
        var zone = new SearchZone(new Location(latitude, longitude));

        latitude.Should().BeGreaterThanOrEqualTo(zone.SouthLatitude).And.BeLessThan(zone.NorthLatitude);
        longitude.Should().BeGreaterThanOrEqualTo(zone.WestLongitude).And.BeLessThan(zone.EastLongitude);
    }

    [Fact]
    public void Points_just_south_and_just_north_of_a_row_border_belong_to_neighbouring_rows()
    {
        var southern = new SearchZone(new Location(44.9999999, 20.4569));

        var northern = new SearchZone(new Location(45.0000001, 20.4569));

        northern.Row.Should().Be(southern.Row + 1);
    }

    [Fact]
    public void Points_just_west_and_just_east_of_a_zone_border_belong_to_neighbouring_zones_of_the_same_row()
    {
        var western = new SearchZone(new Location(44.8176, 20.4569));
        var border = western.EastLongitude;

        var eastern = new SearchZone(new Location(44.8176, border + 0.0000001));

        eastern.Should().Be(new SearchZone(western.Row, western.Column + 1));
    }

    [Fact]
    public void Points_of_the_same_zone_give_the_same_row_and_column()
    {
        var zone = new SearchZone(new Location(44.8176, 20.4569));

        var sameZone = new SearchZone(new Location(zone.SouthLatitude + 0.0001, zone.EastLongitude - 0.0001));

        sameZone.Should().Be(zone);
    }

    [Theory]
    [InlineData(10000, 0)]
    [InlineData(-10001, 0)]
    [InlineData(4979, 25000)]
    [InlineData(4979, -25000)]
    public void Search_zone_outside_the_grid_is_rejected(int row, int column)
    {
        var creation = () => new SearchZone(row, column);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(90, 180)]
    [InlineData(-90, -180)]
    [InlineData(0, 180)]
    public void Point_on_a_pole_or_on_the_180th_meridian_belongs_to_a_zone_of_the_grid(double latitude, double longitude)
    {
        var zone = new SearchZone(new Location(latitude, longitude));

        var sameZone = () => new SearchZone(zone.Row, zone.Column);

        sameZone.Should().NotThrow();
    }
}
