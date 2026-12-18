using Exploration.Domain.Locations;
using Exploration.Domain.SurveyAnswers;
using Exploration.Domain.Tours;
using FluentAssertions;
using Xunit;

namespace Exploration.Tests.Unit.SurveyAnswers;

public class SurveyResultsTests
{
    private static readonly MostWantedArea Fortress = new(new Location(45.2517, 19.8659), 3);

    private static SurveyResults CreateResults(int answerCount, List<DifficultyVote> difficultyVotes, List<TagVote> tagVotes)
    {
        return new SurveyResults(answerCount, difficultyVotes, tagVotes, [], answerCount, Fortress);
    }

    [Fact]
    public void Survey_with_fewer_than_five_answers_gives_no_tour_suggestion()
    {
        var results = CreateResults(4, [new DifficultyVote(TourDifficulty.Easy, 4)], [new TagVote("tvrđava", 4)]);

        var suggestion = results.SuggestTour();

        suggestion.Should().BeNull();
    }

    [Fact]
    public void Suggested_difficulty_is_the_one_with_the_most_votes_without_tied_difficulties()
    {
        var results = CreateResults(5,
            [new DifficultyVote(TourDifficulty.Easy, 2), new DifficultyVote(TourDifficulty.Hard, 4), new DifficultyVote(TourDifficulty.Moderate, 3)],
            [new TagVote("tvrđava", 5)]);

        var suggestion = results.SuggestTour();

        suggestion!.Difficulty.Should().Be(TourDifficulty.Hard);
        suggestion.TiedDifficulties.Should().BeEmpty();
        suggestion.Area.Should().Be(Fortress);
    }

    [Fact]
    public void Of_difficulties_tied_for_the_most_votes_the_easier_one_is_suggested_and_all_tied_ones_are_listed()
    {
        var results = CreateResults(5,
            [new DifficultyVote(TourDifficulty.Hard, 3), new DifficultyVote(TourDifficulty.Moderate, 3), new DifficultyVote(TourDifficulty.Easy, 1)],
            [new TagVote("tvrđava", 5)]);

        var suggestion = results.SuggestTour();

        suggestion!.Difficulty.Should().Be(TourDifficulty.Moderate);
        suggestion.TiedDifficulties.Should().BeEquivalentTo([TourDifficulty.Moderate, TourDifficulty.Hard]);
    }

    [Fact]
    public void At_most_three_tags_with_the_most_votes_are_suggested_and_a_tie_at_the_limit_goes_to_the_alphabetically_earlier_tag()
    {
        var results = CreateResults(5,
            [new DifficultyVote(TourDifficulty.Easy, 5)],
            [new TagVote("muzej", 2), new TagVote("tvrđava", 5), new TagVote("istorija", 2), new TagVote("dunav", 3), new TagVote("vino", 1)]);

        var suggestion = results.SuggestTour();

        suggestion!.Tags.Should().Equal("tvrđava", "dunav", "istorija");
    }
}
