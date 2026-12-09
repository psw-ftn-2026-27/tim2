using Exploration.Domain.Locations;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.SurveyAnswers;

public class SurveyResultsCalculatorTests
{
    private static readonly Guid Survey = Guid.NewGuid();
    private static readonly Location Fortress = new(45.2517, 19.8659);
    private static readonly Location NearFortress = new(45.2600, 19.8700);
    private static readonly Location RiverBeach = new(45.2397, 19.8513);
    private static readonly Location Belgrade = new(44.8125, 20.4612);
    private static readonly Location NearBelgrade = new(44.8150, 20.4650);

    private readonly SurveyResultsCalculator _calculator = new();

    private static SurveyAnswer CreateAnswer(List<TourDifficulty> difficulties, List<string> tags, TransportMode? transport)
    {
        return new SurveyAnswer(Survey, Guid.NewGuid(), new AnswerChoices(difficulties, tags, Fortress, transport));
    }

    private static SurveyAnswer CreateAnswerAt(Location location)
    {
        return new SurveyAnswer(Survey, Guid.NewGuid(), new AnswerChoices([TourDifficulty.Easy], ["tvrđava"], location, null));
    }

    [Fact]
    public void Every_answer_gives_one_vote_to_each_of_its_difficulties_and_tags_counting_tags_regardless_of_case()
    {
        List<SurveyAnswer> answers =
        [
            CreateAnswer([TourDifficulty.Easy, TourDifficulty.Hard], ["tvrđava", "dunav"], null),
            CreateAnswer([TourDifficulty.Easy], ["Tvrđava"], null)
        ];

        var results = _calculator.Calculate(answers);

        results.DifficultyVotes.Should().BeEquivalentTo([new DifficultyVote(TourDifficulty.Easy, 2), new DifficultyVote(TourDifficulty.Hard, 1)]);
        results.TagVotes.Should().HaveCount(2);
        results.TagVotes.Should().ContainSingle(vote => string.Equals(vote.Tag, "tvrđava", StringComparison.OrdinalIgnoreCase))
            .Which.VoteCount.Should().Be(2);
        results.TagVotes.Should().ContainSingle(vote => vote.Tag == "dunav").Which.VoteCount.Should().Be(1);
    }

    [Fact]
    public void Difficulties_and_tags_are_ordered_from_the_most_to_the_fewest_votes()
    {
        List<SurveyAnswer> answers =
        [
            CreateAnswer([TourDifficulty.Easy, TourDifficulty.Hard], ["muzej"], null),
            CreateAnswer([TourDifficulty.Moderate, TourDifficulty.Hard], ["dunav", "muzej"], null),
            CreateAnswer([TourDifficulty.Moderate, TourDifficulty.Hard], ["tvrđava", "dunav", "muzej"], null)
        ];

        var results = _calculator.Calculate(answers);

        results.DifficultyVotes.Select(vote => vote.Difficulty).Should().Equal(TourDifficulty.Hard, TourDifficulty.Moderate, TourDifficulty.Easy);
        results.TagVotes.Select(vote => vote.Tag).Should().Equal("muzej", "dunav", "tvrđava");
    }

    [Fact]
    public void Answers_without_a_transport_are_counted_apart_from_answers_with_one()
    {
        List<SurveyAnswer> answers =
        [
            CreateAnswer([TourDifficulty.Easy], ["tvrđava"], TransportMode.Walking),
            CreateAnswer([TourDifficulty.Easy], ["tvrđava"], null),
            CreateAnswer([TourDifficulty.Easy], ["tvrđava"], TransportMode.Walking),
            CreateAnswer([TourDifficulty.Easy], ["tvrđava"], TransportMode.Car)
        ];

        var results = _calculator.Calculate(answers);

        results.TransportCounts.Should().BeEquivalentTo([new TransportCount(TransportMode.Walking, 2), new TransportCount(TransportMode.Car, 1)]);
        results.WithoutTransportCount.Should().Be(1);
    }

    [Fact]
    public void Most_wanted_area_is_the_two_kilometer_circle_around_the_answer_that_holds_the_most_other_answers()
    {
        List<SurveyAnswer> answers =
        [
            CreateAnswerAt(RiverBeach),
            CreateAnswerAt(NearFortress),
            CreateAnswerAt(Fortress),
            CreateAnswerAt(Belgrade)
        ];

        var results = _calculator.Calculate(answers);

        results.MostWantedArea.Should().Be(new MostWantedArea(Fortress, 3));
    }

    [Fact]
    public void Of_two_circles_holding_the_same_number_of_answers_the_one_around_the_earliest_answer_is_chosen()
    {
        var earliest = CreateAnswerAt(Fortress);
        var second = CreateAnswerAt(Belgrade);
        var third = CreateAnswerAt(NearFortress);
        var latest = CreateAnswerAt(NearBelgrade);

        var results = _calculator.Calculate([latest, third, second, earliest]);

        results.MostWantedArea.Should().Be(new MostWantedArea(Fortress, 2));
    }

    [Fact]
    public void Without_answers_there_is_no_most_wanted_area_and_no_votes()
    {
        var results = _calculator.Calculate([]);

        results.MostWantedArea.Should().BeNull();
        results.DifficultyVotes.Should().BeEmpty();
        results.TagVotes.Should().BeEmpty();
    }
}
