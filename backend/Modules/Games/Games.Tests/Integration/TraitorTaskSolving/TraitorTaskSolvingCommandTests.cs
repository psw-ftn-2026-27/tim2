using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorTaskSolving;
using Games.Domain.TraitorGames;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorTaskSolving;

public class TraitorTaskSolvingCommandTests : BaseIntegrationTest
{
    public TraitorTaskSolvingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static readonly Guid GameId = TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer.Id;

    [Fact]
    public async Task Answer_within_the_range_of_the_task_is_written_to_the_players_task()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{GameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameId);
        var answer = stored.Players.Single(player => player.PlayerId == WellKnownUsers.FourthExplorer).Tasks
            .Single(task => task.QuizId == QuizSeed.PublishedSynagogue.Id).Answer;
        answer.Should().NotBeNull();
        answer!.OptionIndex.Should().Be(0);
        answer.IsCorrect.Should().BeTrue();
    }

    // Without the concurrency token the second answer to the same task would overwrite the first one.
    [Fact]
    public async Task Second_of_two_simultaneous_answers_to_the_same_task_is_turned_away()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var game = lateContext.TraitorGames.Single(game => game.Id == GameId);
        await client.PostAsJsonAsync($"/api/games/traitor-games/{GameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));
        game.AnswerTask(WellKnownUsers.FourthExplorer, QuizSeed.PublishedSynagogue.Id, new TraitorTaskAnswer(1, false), DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameId);
        var answer = stored.Players.Single(player => player.PlayerId == WellKnownUsers.FourthExplorer).Tasks
            .Single(task => task.QuizId == QuizSeed.PublishedSynagogue.Id).Answer;
        answer.Should().NotBeNull();
        answer!.OptionIndex.Should().Be(0);
    }

    [Fact]
    public async Task Answer_after_the_traitor_is_gone_cancels_the_game_and_is_not_written()
    {
        var gameId = TraitorGameSeed.SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Id;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{gameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == gameId);
        stored.Status.Should().Be(TraitorGameStatus.Cancelled);
        stored.Players.SelectMany(player => player.Tasks).Should().OnlyContain(task => task.Answer == null);
    }

    [Fact]
    public async Task Answer_without_a_saved_position_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{GameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SixthExplorer).Tasks.Should().OnlyContain(task => task.Answer == null);
    }

    [Fact]
    public async Task Answer_from_outside_the_range_of_the_task_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{GameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SecondExplorer).Tasks
            .Single(task => task.QuizId == QuizSeed.PublishedSynagogue.Id).Answer.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer_a_traitor_task()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{GameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer_a_traitor_task()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{GameId}/tasks/{QuizSeed.PublishedSynagogue.Id}/answers", new AnswerTraitorTaskDto(0));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
