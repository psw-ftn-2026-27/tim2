using System.Net.Http.Json;
using Exploration.Application.SurveyAnswering;
using Exploration.Application.SurveyAnswers;
using Exploration.Domain.Surveys;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.SurveyAnswering;

public class SurveyAnsweringQueryTests : BaseIntegrationTest
{
    public SurveyAnsweringQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_sees_only_published_surveys_marked_with_those_they_answered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<PublishedSurveyDto>>("/api/exploration/surveys/published", JsonOptions);

        var publishedIds = SurveySeed.All.Where(survey => survey.Status == SurveyStatus.Published).Select(survey => survey.Id);
        var answeredIds = SurveyAnswerSeed.All.Where(answer => answer.TouristId == WellKnownUsers.Explorer).Select(answer => answer.SurveyId);
        page!.Items.Select(survey => survey.Id).Should().BeEquivalentTo(publishedIds);
        page.Items.Where(survey => survey.IsAnswered).Select(survey => survey.Id).Should().BeEquivalentTo(answeredIds.Intersect(publishedIds));
        page.Items.Should().Contain(survey => !survey.IsAnswered);
    }

    [Fact]
    public async Task Tourist_gets_their_own_answer_and_not_another_tourists()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var answer = await client.GetFromJsonAsync<SurveyAnswerDto>(
            $"/api/exploration/surveys/{SurveySeed.PublishedTransportPreferences.Id}/answers/mine", JsonOptions);

        var seeded = SurveyAnswerSeed.SecondExplorersHardRiverAnswer;
        answer!.Difficulties.Should().Equal(seeded.Choices.Difficulties);
        answer.Tags.Should().Equal(seeded.Choices.Tags);
        answer.Latitude.Should().Be(seeded.Choices.Location.Latitude);
        answer.Longitude.Should().Be(seeded.Choices.Location.Longitude);
        answer.Transport.Should().Be(seeded.Choices.Transport);
    }
}
