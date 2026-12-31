using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Games.Application.TraitorGamePlaying;
using Games.Domain.TraitorGames;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGamePlaying;

public class TraitorGamePlayingQueryTests : BaseIntegrationTest
{
    public TraitorGamePlayingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Game_view_holds_only_the_players_role_and_tasks_and_neither_the_traitor_nor_full_emails()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer;

        var response = await client.GetAsync($"/api/games/traitor-games/{seeded.Id}");

        var body = await response.Content.ReadAsStringAsync();
        var game = await response.Content.ReadFromJsonAsync<TraitorGameDto>(JsonOptions);
        game!.IsTraitor.Should().BeFalse();
        game.Tasks.Select(task => task.QuizId).Should().BeEquivalentTo([QuizSeed.RetiredSynagogueGarden.Id, QuizSeed.PublishedSynagogue.Id]);
        game.Players.Select(player => player.PlayerId).Should().BeEquivalentTo(seeded.Players.Select(player => player.PlayerId));
        game.Players.Should().Contain(new TraitorPlayerDto(WellKnownUsers.SecondExplorer, "second-explorer", false));
        CountOf(seeded.TraitorId!.Value, body).Should().Be(1);
        body.Should().NotContain("@")
            .And.NotContain(QuizSeed.PublishedFreedomSquare.Id.ToString())
            .And.NotContain(QuizSeed.PublishedNameOfMaryChurch.Id.ToString());
    }

    // SecondExplorer voted for SixthExplorer. Every other ID is there only once, in the list of players, so it marks
    // neither someone else's vote nor the traitor.
    [Fact]
    public async Task Game_view_during_the_voting_holds_the_players_own_vote_and_the_counts_and_neither_other_votes_nor_the_traitor()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer;

        var response = await client.GetAsync($"/api/games/traitor-games/{seeded.Id}");

        var body = await response.Content.ReadAsStringAsync();
        var game = await response.Content.ReadFromJsonAsync<TraitorGameDto>(JsonOptions);
        game!.Status.Should().Be(TraitorGameStatus.Voting);
        game.IsInTaskPhase.Should().BeFalse();
        game.Voting!.EndsAt.Should().BeCloseTo(seeded.VotingEndsAt()!.Value, TimeSpan.FromMilliseconds(1));
        game.Voting.VotedCount.Should().Be(3);
        game.Voting.PlayerCount.Should().Be(4);
        game.Voting.VotedForPlayerId.Should().Be(WellKnownUsers.SixthExplorer);
        game.Players.Where(player => player.PlayerId != WellKnownUsers.SixthExplorer).Should().OnlyContain(player => CountOf(player.PlayerId, body) == 1);
    }

    [Fact]
    public async Task Player_who_left_the_game_gets_only_that_state_and_the_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInVotingThatFifthExplorerLeft;

        var game = await client.GetFromJsonAsync<TraitorGameDto>($"/api/games/traitor-games/{seeded.Id}", JsonOptions);

        game.Should().BeEquivalentTo(new TraitorGameDto
        {
            GameId = seeded.Id,
            ChallengeId = seeded.ChallengeId,
            Status = TraitorGameStatus.Voting,
            HasLeft = true
        });
    }

    // Five players accepted the offer and one of them left, so four are still awaited.
    [Fact]
    public async Task Others_see_who_left_the_game_and_that_player_is_not_counted_among_the_voters()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInVotingThatFifthExplorerLeft;

        var game = await client.GetFromJsonAsync<TraitorGameDto>($"/api/games/traitor-games/{seeded.Id}", JsonOptions);

        game!.HasLeft.Should().BeFalse();
        game.Players.Where(player => player.HasLeft).Select(player => player.PlayerId).Should().Equal(WellKnownUsers.FifthExplorer);
        game.Players.Should().HaveCount(5);
        game.Voting!.VotedCount.Should().Be(1);
        game.Voting.PlayerCount.Should().Be(4);
    }

    [Fact]
    public async Task Cancelled_game_is_shown_with_the_traitor_and_the_challenge_and_nothing_else()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        var seeded = TraitorGameSeed.RiverbankGameCancelledWhenTheTraitorLeft;

        var game = await client.GetFromJsonAsync<TraitorGameDto>($"/api/games/traitor-games/{seeded.Id}", JsonOptions);

        game.Should().BeEquivalentTo(new TraitorGameDto
        {
            GameId = seeded.Id,
            ChallengeId = seeded.ChallengeId,
            Status = TraitorGameStatus.Cancelled,
            HasLeft = false,
            TraitorName = "second-explorer"
        });
    }

    private static int CountOf(Guid id, string body)
    {
        return Regex.Matches(body, id.ToString()).Count;
    }

    [Fact]
    public async Task Game_view_is_refused_to_a_player_who_is_not_in_the_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Game_view_holds_the_state_and_the_distance_of_each_task_and_whether_the_task_phase_lasts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var game = await client.GetFromJsonAsync<TraitorGameDto>($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer.Id}", JsonOptions);

        game!.IsInTaskPhase.Should().BeTrue();
        var answered = game.Tasks.Single(task => task.QuizId == QuizSeed.RetiredSynagogueGarden.Id);
        answered.IsCorrect.Should().BeTrue();
        answered.Name.Should().Be(QuizSeed.RetiredSynagogueGarden.Name);
        var unanswered = game.Tasks.Single(task => task.QuizId == QuizSeed.PublishedSynagogue.Id);
        unanswered.IsCorrect.Should().BeNull();
        unanswered.MetersToRange.Should().BePositive();
    }

    [Fact]
    public async Task Quiz_retired_after_the_game_started_stays_a_task_with_its_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var retiredQuiz = QuizSeed.RetiredSynagogueGarden;

        var game = await client.GetFromJsonAsync<TraitorGameDto>($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer.Id}", JsonOptions);

        var task = game!.Tasks.Single(task => task.QuizId == retiredQuiz.Id);
        task.Location!.Latitude.Should().Be(retiredQuiz.Location!.Location.Latitude);
        task.Location.Longitude.Should().Be(retiredQuiz.Location.Location.Longitude);
    }

    // FourthExplorer locked PublishedSynagogue, which lasts, and PublishedFreedomSquare, which is still pending.
    [Fact]
    public async Task Game_view_of_the_traitor_holds_the_started_lock_and_not_the_pending_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock;

        var game = await client.GetFromJsonAsync<TraitorGameDto>($"/api/games/traitor-games/{seeded.Id}", JsonOptions);

        game!.StartedLocks.Select(pointLock => pointLock.QuizId).Should().Equal(QuizSeed.PublishedSynagogue.Id);
        game.StartedLocks.Single().IsActive.Should().BeTrue();
    }

    // The traitor's ID is there only once, in the list of players, so the started lock tells neither who activated
    // it nor who was in range; the pending lock is on no task of SecondExplorer, so its quiz is nowhere in the body.
    [Fact]
    public async Task Game_view_of_another_player_holds_the_started_lock_without_who_activated_it_and_not_the_pending_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock;

        var response = await client.GetAsync($"/api/games/traitor-games/{seeded.Id}");

        var body = await response.Content.ReadAsStringAsync();
        var game = await response.Content.ReadFromJsonAsync<TraitorGameDto>(JsonOptions);
        game!.StartedLocks.Select(pointLock => pointLock.QuizId).Should().Equal(QuizSeed.PublishedSynagogue.Id);
        CountOf(seeded.TraitorId!.Value, body).Should().Be(1);
        body.Should().NotContain(QuizSeed.PublishedFreedomSquare.Id.ToString());
    }
}
