using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Regions;

public class PreferredRegionsTests
{
    private static readonly Location Belgrade = new(44.8176, 20.4569);
    private static readonly Location NoviSad = new(45.2551, 19.8451);

    [Fact]
    public void Region_that_overlaps_an_existing_one_cannot_be_added()
    {
        var regions = CreateWithBelgradeAndNoviSad();
        var nearBelgrade = new RegionArea(new Location(44.8431, 20.4011), 5);

        var adding = () => regions.AddRegion("Zemun", nearBelgrade);

        adding.Should().Throw<DomainException>();
        regions.Regions.Should().HaveCount(2);
    }

    [Fact]
    public void Region_that_only_touches_an_existing_one_can_be_added()
    {
        var center = new Location(0, 0);
        var neighbour = new Location(0, 0.1);
        var distanceKm = center.DistanceInMetersTo(neighbour) / 1000;
        var regions = new PreferredRegions(WellKnownUsers.Explorer);
        regions.AddRegion("Zapad", new RegionArea(center, distanceKm / 2));

        regions.AddRegion("Istok", new RegionArea(neighbour, distanceKm / 2));

        regions.Regions.Should().HaveCount(2);
    }

    [Fact]
    public void Tourist_with_five_regions_cannot_add_a_sixth()
    {
        var regions = new PreferredRegions(WellKnownUsers.Explorer);
        regions.AddRegion("Prva", new RegionArea(new Location(41, 20), 5));
        regions.AddRegion("Druga", new RegionArea(new Location(42, 20), 5));
        regions.AddRegion("Treća", new RegionArea(new Location(43, 20), 5));
        regions.AddRegion("Četvrta", new RegionArea(new Location(44, 20), 5));
        regions.AddRegion("Peta", new RegionArea(new Location(45, 20), 5));

        var adding = () => regions.AddRegion("Šesta", new RegionArea(new Location(46, 20), 5));

        adding.Should().Throw<DomainException>();
        regions.Regions.Should().HaveCount(5);
    }

    [Theory]
    [InlineData("Beograd")]
    [InlineData("BEOGRAD")]
    [InlineData("  Beograd ")]
    public void Region_with_the_name_of_an_existing_one_cannot_be_added(string name)
    {
        var regions = CreateWithBelgradeAndNoviSad();

        var adding = () => regions.AddRegion(name, new RegionArea(new Location(43.3209, 21.8958), 5));

        adding.Should().Throw<DomainException>();
        regions.Regions.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Region_without_a_name_cannot_be_added(string name)
    {
        var regions = new PreferredRegions(WellKnownUsers.Explorer);

        var adding = () => regions.AddRegion(name, new RegionArea(Belgrade, 5));

        adding.Should().Throw<DomainException>();
        regions.Regions.Should().BeEmpty();
    }

    [Fact]
    public void Region_can_be_changed_to_overlap_its_own_old_position()
    {
        var regions = CreateWithBelgradeAndNoviSad();
        var region = regions.Regions[0];
        var moved = new RegionArea(new Location(44.8200, 20.4600), 6);

        regions.ChangeRegion(region.Id, "Beograd", moved);

        region.Area.Should().Be(moved);
    }

    [Fact]
    public void Region_cannot_be_changed_to_overlap_another_region()
    {
        var regions = CreateWithBelgradeAndNoviSad();
        var region = regions.Regions[0];

        var changing = () => regions.ChangeRegion(region.Id, "Beograd", new RegionArea(NoviSad, 5));

        changing.Should().Throw<DomainException>();
        region.Area.Center.Should().Be(Belgrade);
    }

    private static PreferredRegions CreateWithBelgradeAndNoviSad()
    {
        var regions = new PreferredRegions(WellKnownUsers.Explorer);
        regions.AddRegion("Beograd", new RegionArea(Belgrade, 5));
        regions.AddRegion("Novi Sad", new RegionArea(NoviSad, 5));
        return regions;
    }
}
