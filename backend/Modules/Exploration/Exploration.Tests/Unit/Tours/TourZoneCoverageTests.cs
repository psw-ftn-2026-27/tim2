using Exploration.Domain.Locations;
using Exploration.Domain.SearchPeriods;
using Exploration.Domain.SearchZones;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class TourZoneCoverageTests
{
    private static readonly Location PointInZone = new(44.2751, 19.8982);
    private static readonly Location PointInAnotherZone = new(44.2900, 19.9200);
    private static readonly Location SecondPointInAnotherZone = new(44.3000, 19.9300);
    private static readonly SearchZone Zone = new(PointInZone);
    private static readonly SearchPeriod PeriodAroundToday = new(
        DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-7), DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7));

    private static Tour CreatePublishableTour(SearchZone sourceZone)
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Tešnjar", new string('o', 100), TourDifficulty.Easy, ["istorija"],
            sourceZone: sourceZone);
        tour.ChangeRecommendedGroupSize(2, 8);
        tour.AddTransportTime(TransportMode.Walking, 60);
        tour.AddKeyPoint("Tešnjar", "Opis tačke.", "/images/tacka.jpg", PointInZone, null, false);
        tour.AddKeyPoint("Kličevac", "Opis tačke.", "/images/tacka.jpg", PointInAnotherZone, null, false);
        tour.SetCalculatedLength(1.5);
        return tour;
    }

    [Fact]
    public void Tour_created_from_a_zone_and_published_in_the_period_with_a_key_point_in_the_zone_covers_the_zone()
    {
        var tour = CreatePublishableTour(Zone);
        tour.Publish();

        var covers = tour.CoversZone(Zone, PeriodAroundToday);

        covers.Should().BeTrue();
    }

    [Fact]
    public void Tour_created_from_another_zone_does_not_cover_the_zone_even_with_a_key_point_in_it()
    {
        var tour = CreatePublishableTour(new SearchZone(PointInAnotherZone));
        tour.Publish();

        var covers = tour.CoversZone(Zone, PeriodAroundToday);

        covers.Should().BeFalse();
    }

    [Fact]
    public void Unpublished_tour_does_not_cover_the_zone()
    {
        var tour = CreatePublishableTour(Zone);

        var covers = tour.CoversZone(Zone, PeriodAroundToday);

        covers.Should().BeFalse();
    }

    [Fact]
    public void Tour_published_outside_the_period_does_not_cover_the_zone()
    {
        var tour = CreatePublishableTour(Zone);
        tour.Publish();

        var covers = tour.CoversZone(Zone, new SearchPeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));

        covers.Should().BeFalse();
    }

    [Fact]
    public void Tour_created_from_a_zone_whose_key_point_was_moved_out_of_it_does_not_cover_the_zone()
    {
        var tour = CreatePublishableTour(Zone);
        var keyPointInZone = tour.KeyPoints.Single(keyPoint => keyPoint.Location == PointInZone);
        tour.ChangeKeyPoint(keyPointInZone.Id, "Tešnjar", "Opis tačke.", "/images/tacka.jpg", SecondPointInAnotherZone, null, false);
        tour.SetCalculatedLength(1.5);
        tour.Publish();

        var covers = tour.CoversZone(Zone, PeriodAroundToday);

        covers.Should().BeFalse();
    }
}
