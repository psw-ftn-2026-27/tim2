using System.Net.Http.Json;
using Exploration.Application.SurveyManagement;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.SurveyManagement;

public class SurveyManagementQueryTests : BaseIntegrationTest
{
    public SurveyManagementQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_lists_only_their_own_surveys()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var surveys = await client.GetFromJsonAsync<List<SurveyDto>>("/api/exploration/surveys/mine", JsonOptions);

        surveys!.Select(survey => survey.Id).Should().BeEquivalentTo(
            SurveySeed.All.Where(survey => survey.AuthorId == WellKnownUsers.Explorer).Select(survey => survey.Id));
        surveys.Should().NotContain(survey => survey.Id == SurveySeed.SecondExplorersDraftFoodTour.Id);
    }
}
