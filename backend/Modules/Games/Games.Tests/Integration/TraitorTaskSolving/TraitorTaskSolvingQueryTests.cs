using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorTaskSolving;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorTaskSolving;

public class TraitorTaskSolvingQueryTests : BaseIntegrationTest
{
    public TraitorTaskSolvingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Opening_a_task_within_its_range_gives_the_question_and_the_options_without_marking_the_correct_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var gameId = TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer.Id;
        var seededQuestion = QuizSeed.PublishedSynagogue.Questions[0];

        var response = await client.GetAsync($"/api/games/traitor-games/{gameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/question");

        var body = await response.Content.ReadAsStringAsync();
        var question = await response.Content.ReadFromJsonAsync<TraitorTaskQuestionDto>(JsonOptions);
        question!.Text.Should().Be(seededQuestion.Text);
        question.Options.Should().Equal(seededQuestion.Options.Select(option => option.Text));
        body.Should().NotContainEquivalentOf("correct");
    }
}
