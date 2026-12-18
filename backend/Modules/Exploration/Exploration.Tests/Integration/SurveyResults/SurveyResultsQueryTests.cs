using System.Net;
using System.Net.Http.Json;
using Exploration.Application.SurveyResults;
using Exploration.Domain.SurveyAnswers;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.SurveyResults;

public class SurveyResultsQueryTests : BaseIntegrationTest
{
    public SurveyResultsQueryTests(ExplorationApiFactory factory) : base(factory) { }

    private static string ResultsUrl(Guid surveyId)
    {
        return $"/api/exploration/surveys/{surveyId}/results";
    }

    // The fortress answer is within 2 km of both other answers, which are farther than 2 km apart.
    [Fact]
    public async Task Author_gets_the_results_of_their_survey_with_votes_the_most_wanted_area_and_the_answers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var survey = SurveySeed.PublishedTransportPreferences;

        var results = await client.GetFromJsonAsync<SurveyResultsDto>(ResultsUrl(survey.Id), JsonOptions);

        var answers = SurveyAnswerSeed.All.Where(answer => answer.SurveyId == survey.Id).ToList();
        var fortress = SurveyAnswerSeed.ExplorersEasyWalkingFortressAnswer.Choices.Location;
        results!.Name.Should().Be(survey.Name);
        results.AnswerCount.Should().Be(answers.Count);
        results.DifficultyVotes.Select(vote => vote.Difficulty).Should().BeEquivalentTo(
            answers.SelectMany(answer => answer.Choices.Difficulties).Distinct());
        results.TagVotes.Should().ContainSingle(vote => vote.Tag == "tvrđava")
            .Which.VoteCount.Should().Be(answers.Count(answer => answer.Choices.Tags.Contains("tvrđava")));
        results.WithoutTransportCount.Should().Be(answers.Count(answer => answer.Choices.Transport is null));
        results.MostWantedArea!.Latitude.Should().Be(fortress.Latitude);
        results.MostWantedArea.Longitude.Should().Be(fortress.Longitude);
        results.MostWantedArea.AnswerCount.Should().Be(answers.Count);
        results.Answers.Select(answer => (answer.Latitude, answer.Longitude)).Should().BeEquivalentTo(
            answers.Select(answer => (answer.Choices.Location.Latitude, answer.Choices.Location.Longitude)));
    }

    [Fact]
    public async Task Author_gets_a_tour_suggestion_in_the_results_of_a_survey_with_at_least_five_answers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var survey = SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour;

        var results = await client.GetFromJsonAsync<SurveyResultsDto>(ResultsUrl(survey.Id), JsonOptions);

        var answers = SurveyAnswerSeed.All.Where(answer => answer.SurveyId == survey.Id).ToList();
        var expected = new SurveyResultsCalculator().Calculate(answers).SuggestTour()!;
        var suggestion = results!.TourSuggestion!;
        suggestion.Difficulty.Should().Be(expected.Difficulty);
        suggestion.TiedDifficulties.Should().Equal(expected.TiedDifficulties);
        suggestion.Tags.Should().Equal(expected.Tags);
        suggestion.Area.Latitude.Should().Be(expected.Area.Center.Latitude);
        suggestion.Area.Longitude.Should().Be(expected.Area.Center.Longitude);
    }

    [Fact]
    public async Task Author_does_not_get_the_results_of_another_authors_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync(ResultsUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_get_survey_results()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(ResultsUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_get_survey_results()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(ResultsUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
