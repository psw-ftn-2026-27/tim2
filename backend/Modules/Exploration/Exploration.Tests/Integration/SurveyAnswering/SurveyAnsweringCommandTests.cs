using System.Net;
using System.Net.Http.Json;
using Exploration.Application.SurveyAnswers;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.SurveyAnswering;

public class SurveyAnsweringCommandTests : BaseIntegrationTest
{
    public SurveyAnsweringCommandTests(ExplorationApiFactory factory) : base(factory) { }

    private static string AnswerUrl(Guid surveyId)
    {
        return $"/api/exploration/surveys/{surveyId}/answers/mine";
    }

    [Fact]
    public async Task Tourist_answers_a_published_survey_and_the_answer_is_stored()
    {
        var touristId = Guid.NewGuid();
        var client = Factory.CreateClientFor(touristId, "explorer");
        var surveyId = SurveySeed.PublishedTransportPreferences.Id;
        var request = new SurveyAnswerDto([TourDifficulty.Moderate], ["vino"], 45.1500, 19.8800, TransportMode.Bicycle);
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();

        var response = await client.PutAsJsonAsync(AnswerUrl(surveyId), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore + 1);
        var stored = assertContext.SurveyAnswers.Single(answer => answer.SurveyId == surveyId && answer.TouristId == touristId);
        stored.Choices.Difficulties.Should().Equal(TourDifficulty.Moderate);
        stored.Choices.Tags.Should().Equal("vino");
        stored.Choices.Location.Latitude.Should().Be(45.1500);
        stored.Choices.Location.Longitude.Should().Be(19.8800);
        stored.Choices.Transport.Should().Be(TransportMode.Bicycle);
    }

    [Fact]
    public async Task Tourist_answers_again_and_the_existing_answer_is_changed_without_a_new_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var surveyId = SurveySeed.PublishedTransportPreferences.Id;
        var request = new SurveyAnswerDto([TourDifficulty.Hard], ["planina", "jezero"], 44.8125, 20.4612, null);
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();

        var response = await client.PutAsJsonAsync(AnswerUrl(surveyId), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore);
        var stored = assertContext.SurveyAnswers.Single(answer => answer.SurveyId == surveyId && answer.TouristId == WellKnownUsers.Explorer);
        stored.Id.Should().Be(SurveyAnswerSeed.ExplorersEasyWalkingFortressAnswer.Id);
        stored.Choices.Difficulties.Should().Equal(TourDifficulty.Hard);
        stored.Choices.Tags.Should().Equal("planina", "jezero");
        stored.Choices.Location.Latitude.Should().Be(44.8125);
        stored.Choices.Location.Longitude.Should().Be(20.4612);
        stored.Choices.Transport.Should().BeNull();
    }

    [Fact]
    public async Task Fifth_answer_leaves_the_author_one_notification_with_a_link_to_the_results()
    {
        var survey = SurveySeed.PublishedMountainWishesWithFourAnswers;
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var request = new SurveyAnswerDto([TourDifficulty.Easy], ["vidikovac"], 45.1510, 19.7120, null);
        var before = await NotificationsOfAsync(survey.AuthorId);

        var response = await client.PutAsJsonAsync(AnswerUrl(survey.Id), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Surveys.Single(stored => stored.Id == survey.Id).IsSuggestionAnnounced.Should().BeTrue();
        var received = (await NotificationsOfAsync(survey.AuthorId))
            .Where(notification => before.All(old => old.Id != notification.Id));
        received.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = "SurveyRecommendation",
            Title = "Tour suggestion available",
            Text = $"Your survey {survey.Name} has enough answers for a tour suggestion.",
            Link = $"/exploration/surveys/{survey.Id}/results"
        });
    }

    [Fact]
    public async Task Changed_answer_does_not_count_as_a_new_one_and_leaves_the_author_no_notification()
    {
        var survey = SurveySeed.PublishedMountainWishesWithFourAnswers;
        var client = Factory.CreateClientFor(SurveyAnswerSeed.FifthExplorersModerateMountainWishAnswer.TouristId, "explorer");
        var request = new SurveyAnswerDto([TourDifficulty.Hard], ["vidikovac"], 45.1510, 19.7120, null);
        var before = await NotificationsOfAsync(survey.AuthorId);

        var response = await client.PutAsJsonAsync(AnswerUrl(survey.Id), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Surveys.Single(stored => stored.Id == survey.Id).IsSuggestionAnnounced.Should().BeFalse();
        (await NotificationsOfAsync(survey.AuthorId)).Should().HaveSameCount(before);
    }

    [Fact]
    public async Task Answer_to_a_closed_survey_is_rejected_and_nothing_is_stored()
    {
        var touristId = Guid.NewGuid();
        var client = Factory.CreateClientFor(touristId, "explorer");
        var request = new SurveyAnswerDto([TourDifficulty.Easy], ["tvrđava"], 45.2517, 19.8659, null);
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();

        var response = await client.PutAsJsonAsync(AnswerUrl(SurveySeed.ClosedTourLength.Id), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore);
        assertContext.SurveyAnswers.Should().NotContain(answer => answer.TouristId == touristId);
    }

    [Fact]
    public async Task Answer_to_a_survey_that_does_not_exist_is_rejected_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new SurveyAnswerDto([TourDifficulty.Easy], ["tvrđava"], 45.2517, 19.8659, null);
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();

        var response = await client.PutAsJsonAsync(AnswerUrl(Guid.NewGuid()), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer_a_survey()
    {
        var client = Factory.CreateClient();
        var request = new SurveyAnswerDto([TourDifficulty.Easy], ["tvrđava"], 45.2517, 19.8659, null);

        var response = await client.PutAsJsonAsync(AnswerUrl(SurveySeed.PublishedTransportPreferences.Id), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new SurveyAnswerDto([TourDifficulty.Easy], ["tvrđava"], 45.2517, 19.8659, null);

        var response = await client.PutAsJsonAsync(AnswerUrl(SurveySeed.PublishedTransportPreferences.Id), request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Tourist_deletes_their_answer_and_it_no_longer_exists()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();

        var response = await client.DeleteAsync(AnswerUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore - 1);
        assertContext.SurveyAnswers.Should().NotContain(answer => answer.Id == SurveyAnswerSeed.ExplorersEasyWalkingFortressAnswer.Id);
    }

    [Fact]
    public async Task Deleting_an_answer_the_tourist_never_gave_is_rejected_and_other_answers_stay()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();

        var response = await client.DeleteAsync(AnswerUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_an_answer()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(AnswerUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_an_answer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync(AnswerUrl(SurveySeed.PublishedTransportPreferences.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
