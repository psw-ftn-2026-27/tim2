using System.Net;
using System.Net.Http.Json;
using Exploration.Application.SurveyManagement;
using Exploration.Domain.Surveys;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.SurveyManagement;

public class SurveyManagementCommandTests : BaseIntegrationTest
{
    public SurveyManagementCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_creates_a_survey_and_it_is_stored_as_a_draft()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new CreateSurveyDto("Nov upitnik", "Opis novog upitnika.");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var surveyCountBefore = arrangeContext.Surveys.Count();

        var response = await client.PostAsJsonAsync("/api/exploration/surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = await response.Content.ReadFromJsonAsync<SurveyDto>(JsonOptions);
        created!.Status.Should().Be(SurveyStatus.Draft);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Surveys.Count().Should().Be(surveyCountBefore + 1);
        var stored = assertContext.Surveys.Single(survey => survey.Id == created.Id);
        stored.AuthorId.Should().Be(WellKnownUsers.Explorer);
        stored.Status.Should().Be(SurveyStatus.Draft);
    }

    [Fact]
    public async Task Anonymous_user_cannot_create_a_survey()
    {
        var client = Factory.CreateClient();
        var request = new CreateSurveyDto("Nov upitnik", "Opis novog upitnika.");

        var response = await client.PostAsJsonAsync("/api/exploration/surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_create_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new CreateSurveyDto("Nov upitnik", "Opis novog upitnika.");

        var response = await client.PostAsJsonAsync("/api/exploration/surveys", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_publishes_their_own_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.DraftNextTourWishes.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Surveys.Single(survey => survey.Id == SurveySeed.DraftNextTourWishes.Id);
        stored.Status.Should().Be(SurveyStatus.Published);
    }

    [Fact]
    public async Task Author_cannot_publish_another_authors_survey_and_it_stays_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.DraftNextTourWishes.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Surveys.Single(survey => survey.Id == SurveySeed.DraftNextTourWishes.Id);
        stored.Status.Should().Be(SurveyStatus.Draft);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_a_survey()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.DraftNextTourWishes.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_publish_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.DraftNextTourWishes.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_closes_their_own_published_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.PublishedTransportPreferences.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Surveys.Single(survey => survey.Id == SurveySeed.PublishedTransportPreferences.Id);
        stored.Status.Should().Be(SurveyStatus.Closed);
    }

    [Fact]
    public async Task Anonymous_user_cannot_close_a_survey()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.PublishedTransportPreferences.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_close_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/exploration/surveys/{SurveySeed.PublishedTransportPreferences.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_deletes_their_own_closed_survey_and_it_no_longer_exists()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var surveyCountBefore = arrangeContext.Surveys.Count();

        var response = await client.DeleteAsync($"/api/exploration/surveys/{SurveySeed.ClosedTourLength.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Surveys.Count().Should().Be(surveyCountBefore - 1);
        assertContext.Surveys.Any(survey => survey.Id == SurveySeed.ClosedTourLength.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Author_deletes_their_own_closed_survey_and_its_answers_are_removed_too()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var answerCountBefore = arrangeContext.SurveyAnswers.Count();
        var closedSurveyAnswerCount = arrangeContext.SurveyAnswers.Count(answer => answer.SurveyId == SurveySeed.ClosedTourLength.Id);

        var response = await client.DeleteAsync($"/api/exploration/surveys/{SurveySeed.ClosedTourLength.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.SurveyAnswers.Count().Should().Be(answerCountBefore - closedSurveyAnswerCount);
        assertContext.SurveyAnswers.Should().NotContain(answer => answer.SurveyId == SurveySeed.ClosedTourLength.Id);
    }

    [Fact]
    public async Task Deleting_a_published_survey_is_rejected_and_the_survey_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/exploration/surveys/{SurveySeed.PublishedTransportPreferences.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Surveys.Single(survey => survey.Id == SurveySeed.PublishedTransportPreferences.Id);
        stored.Status.Should().Be(SurveyStatus.Published);
    }

    [Fact]
    public async Task Deleting_a_closed_survey_a_tour_was_created_from_is_rejected_and_the_survey_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var survey = SurveySeed.ClosedFortressWishesWithFiveAnswersAndATour;

        var response = await client.DeleteAsync($"/api/exploration/surveys/{survey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Surveys.Any(stored => stored.Id == survey.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_survey()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/exploration/surveys/{SurveySeed.ClosedTourLength.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_survey()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/exploration/surveys/{SurveySeed.ClosedTourLength.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
