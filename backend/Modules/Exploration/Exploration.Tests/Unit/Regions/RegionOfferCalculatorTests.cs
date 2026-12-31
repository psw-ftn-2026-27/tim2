using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.Regions;

public class RegionOfferCalculatorTests
{
    private static readonly Location Center = new(44.8176, 20.4569);
    private static readonly Location NearCenter = new(44.8180, 20.4575);
    private static readonly Location FarFromCenter = new(44.8231, 20.4504);
    private static readonly RegionArea Area = new(Center, 3);

    private readonly RegionOfferCalculator _calculator = new(new TourPreferenceMatcher());

    private static Tour CreatePublishedTour(Location start, int price, params TransportTime[] times)
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja gradom", new string('o', 100), TourDifficulty.Easy, ["istorija"]);
        tour.ChangeRecommendedGroupSize(2, 8);
        tour.ChangePrice(price);
        foreach (var time in times)
        {
            tour.AddTransportTime(time.Transport, time.Minutes);
        }
        tour.AddKeyPoint("Početak", "Opis tačke.", "/images/tacka.jpg", start, null, false);
        tour.AddKeyPoint("Kraj", "Opis tačke.", "/images/tacka.jpg", Center, null, true);
        tour.SetCalculatedLength(1.5);
        tour.Publish();
        return tour;
    }

    private static Tour CreateWalkingTour(Location start, int price)
    {
        return CreatePublishedTour(start, price, new TransportTime(TransportMode.Walking, 60));
    }

    private static TourPreference CreatePreference(List<TourDifficulty> difficulties, List<TransportMode> transportModes, List<string> tags)
    {
        return new TourPreference(Guid.NewGuid(), new PreferenceCriteria(difficulties, transportModes, tags), false);
    }

    public static TheoryData<TourPreference?, List<PreferenceCriterion>> IncompletePreferences => new()
    {
        { CreatePreference([], [TransportMode.Walking], ["istorija"]), [PreferenceCriterion.Difficulty] },
        { CreatePreference([TourDifficulty.Easy], [], ["istorija"]), [PreferenceCriterion.Transport] },
        { CreatePreference([TourDifficulty.Easy], [TransportMode.Walking], []), [PreferenceCriterion.Tag] },
        { null, [PreferenceCriterion.Difficulty, PreferenceCriterion.Transport, PreferenceCriterion.Tag] }
    };

    [Theory]
    [MemberData(nameof(IncompletePreferences))]
    public void Matching_tours_are_not_counted_when_the_preferences_are_missing_or_incomplete(
        TourPreference? preference, List<PreferenceCriterion> expectedMissing)
    {
        var tour = CreateWalkingTour(NearCenter, 500);

        var offer = _calculator.Calculate(Area, [tour], [], preference, DateTime.UtcNow);

        offer.MatchingTourCount.Should().BeNull();
        offer.MissingCriteria.Should().BeEquivalentTo(expectedMissing);
    }

    [Fact]
    public void Average_time_is_calculated_for_each_chosen_transport_only_from_the_tours_that_have_it()
    {
        List<Tour> tours =
        [
            CreatePublishedTour(NearCenter, 500, new TransportTime(TransportMode.Walking, 60), new TransportTime(TransportMode.Car, 10)),
            CreatePublishedTour(NearCenter, 500, new TransportTime(TransportMode.Walking, 95)),
            CreatePublishedTour(NearCenter, 500, new TransportTime(TransportMode.Car, 20))
        ];
        var preference = CreatePreference([TourDifficulty.Easy], [TransportMode.Walking, TransportMode.Bicycle], ["istorija"]);

        var offer = _calculator.Calculate(Area, tours, [], preference, DateTime.UtcNow);

        offer.AverageTimes.Should().BeEquivalentTo(
        [
            new AverageTransportTime(TransportMode.Walking, 77.5),
            new AverageTransportTime(TransportMode.Bicycle, null)
        ]);
    }

    [Fact]
    public void Tour_with_a_hidden_start_counts_in_the_offer_but_the_nearest_is_the_next_visible_one()
    {
        var hidden = CreateWalkingTour(NearCenter, 200);
        var visible = CreateWalkingTour(FarFromCenter, 900);

        var offer = _calculator.Calculate(Area, [hidden, visible], [hidden], null, DateTime.UtcNow);

        offer.TourCount.Should().Be(2);
        offer.LowestPrice.Should().Be(200);
        offer.HighestPrice.Should().Be(900);
        offer.NearestTour!.TourId.Should().Be(visible.Id);
        offer.NearestTour.DistanceKm.Should().BeApproximately(Center.DistanceInMetersTo(FarFromCenter) / 1000, 0.001);
    }

    [Fact]
    public void There_is_no_nearest_tour_when_every_start_is_hidden()
    {
        List<Tour> tours = [CreateWalkingTour(NearCenter, 200), CreateWalkingTour(FarFromCenter, 900)];

        var offer = _calculator.Calculate(Area, tours, tours, null, DateTime.UtcNow);

        offer.TourCount.Should().Be(2);
        offer.NearestTour.Should().BeNull();
    }

    [Theory]
    [InlineData(29, 1)]
    [InlineData(31, 0)]
    public void Only_a_tour_first_published_in_the_last_thirty_days_counts_as_recent(int daysSincePublishing, int expectedCount)
    {
        var tour = CreateWalkingTour(NearCenter, 500);
        tour.Archive();
        tour.Reactivate();
        var now = tour.PublishedAt!.Value.AddDays(daysSincePublishing);

        var offer = _calculator.Calculate(Area, [tour], [], null, now);

        offer.RecentTourCount.Should().Be(expectedCount);
    }
}
