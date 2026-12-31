using Exploration.Domain.TourPreferences;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.TourPreferences;

public class PreferenceCriteriaTests
{
    [Fact]
    public void Criteria_without_any_difficulty_transport_mode_or_tag_is_rejected()
    {
        var creation = () => new PreferenceCriteria([], [], []);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Criteria_with_only_a_difficulty_is_valid()
    {
        var criteria = new PreferenceCriteria([TourDifficulty.Moderate], [], []);

        criteria.Difficulties.Should().Equal(TourDifficulty.Moderate);
    }

    [Fact]
    public void Criteria_with_only_a_transport_mode_is_valid()
    {
        var criteria = new PreferenceCriteria([], [TransportMode.Bicycle], []);

        criteria.TransportModes.Should().Equal(TransportMode.Bicycle);
    }

    [Fact]
    public void Criteria_with_only_a_tag_is_valid()
    {
        var criteria = new PreferenceCriteria([], [], ["istorija"]);

        criteria.Tags.Should().Equal("istorija");
    }

    [Theory]
    [InlineData("istorija", "istorija")]
    [InlineData("Istorija", "istorija")]
    public void Criteria_with_a_repeated_tag_is_rejected(string firstTag, string secondTag)
    {
        var creation = () => new PreferenceCriteria([], [], [firstTag, secondTag]);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_matches_when_it_matches_every_kind_of_criterion_that_is_filled_in()
    {
        var criteria = new PreferenceCriteria([TourDifficulty.Easy, TourDifficulty.Moderate], [TransportMode.Walking], ["istorija"]);

        var matches = criteria.Matches(TourDifficulty.Moderate, [TransportMode.Car, TransportMode.Walking], ["grad", "istorija"]);

        matches.Should().BeTrue();
    }

    [Fact]
    public void Tour_of_another_difficulty_does_not_match()
    {
        var criteria = new PreferenceCriteria([TourDifficulty.Easy], [TransportMode.Walking], ["istorija"]);

        var matches = criteria.Matches(TourDifficulty.Hard, [TransportMode.Walking], ["istorija"]);

        matches.Should().BeFalse();
    }

    [Fact]
    public void Tour_without_any_of_the_transport_modes_does_not_match()
    {
        var criteria = new PreferenceCriteria([], [TransportMode.Walking], []);

        var matches = criteria.Matches(TourDifficulty.Easy, [TransportMode.Car], []);

        matches.Should().BeFalse();
    }

    [Fact]
    public void Tour_without_any_of_the_tags_does_not_match()
    {
        var criteria = new PreferenceCriteria([], [], ["istorija"]);

        var matches = criteria.Matches(TourDifficulty.Easy, [], ["priroda"]);

        matches.Should().BeFalse();
    }

    [Fact]
    public void Kinds_of_criteria_left_empty_match_every_tour()
    {
        var criteria = new PreferenceCriteria([TourDifficulty.Hard], [], []);

        var matches = criteria.Matches(TourDifficulty.Hard, [], []);

        matches.Should().BeTrue();
    }

    [Fact]
    public void Tags_match_regardless_of_case()
    {
        var criteria = new PreferenceCriteria([], [], ["Istorija"]);

        var matches = criteria.Matches(TourDifficulty.Easy, [], ["istorija"]);

        matches.Should().BeTrue();
    }
}
