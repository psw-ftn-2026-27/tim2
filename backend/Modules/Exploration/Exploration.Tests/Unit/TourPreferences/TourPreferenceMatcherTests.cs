using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.TourPreferences;

public class TourPreferenceMatcherTests
{
    private readonly TourPreferenceMatcher _matcher = new();

    // The preferences every tour below is compared with: easy or moderate, walking or bicycle, history or nature.
    private static TourPreference CreatePreference()
    {
        return new TourPreference(Guid.NewGuid(), new PreferenceCriteria(
            [TourDifficulty.Easy, TourDifficulty.Moderate],
            [TransportMode.Walking, TransportMode.Bicycle],
            ["istorija", "priroda"]), false);
    }

    private static Tour CreateTour(TourDifficulty difficulty, TransportMode transport, string tag)
    {
        var tour = new Tour(Guid.NewGuid(), "Šetnja tvrđavom", "Opis ture.", difficulty, [tag, "tvrđava"]);
        tour.AddTransportTime(transport, 60);
        return tour;
    }

    [Theory]
    [InlineData(TourDifficulty.Easy, TransportMode.Walking, "istorija", true)]
    [InlineData(TourDifficulty.Moderate, TransportMode.Bicycle, "PRIRODA", true)]
    [InlineData(TourDifficulty.Hard, TransportMode.Walking, "istorija", false)]
    [InlineData(TourDifficulty.Easy, TransportMode.Car, "istorija", false)]
    [InlineData(TourDifficulty.Easy, TransportMode.Walking, "vino", false)]
    public void Tour_matches_only_with_a_chosen_difficulty_transport_and_tag_regardless_of_case(
        TourDifficulty difficulty, TransportMode transport, string tag, bool expected)
    {
        var tour = CreateTour(difficulty, transport, tag);

        var matches = _matcher.Matches(CreatePreference(), tour);

        matches.Should().Be(expected);
    }
}
