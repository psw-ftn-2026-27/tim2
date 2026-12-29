using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorGameVoting;
using Games.Domain.TraitorGames;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGameVoting;

public class TraitorGameVotingCommandTests : BaseIntegrationTest
{
    public TraitorGameVotingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static readonly Guid VotingGameId = TraitorGameSeed.SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Id;
    private static readonly Guid EndedTaskPhaseGameId = TraitorGameSeed.SynagogueEveningGameWithEndedTaskPhase.Id;

    [Fact]
    public async Task Last_vote_is_written_and_finishes_the_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{VotingGameId}/votes", new CastTraitorVoteDto(WellKnownUsers.SeventhExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == VotingGameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.EighthExplorer).Vote.Should().Be(new TraitorVote(WellKnownUsers.SeventhExplorer));
        stored.Status.Should().Be(TraitorGameStatus.Finished);
    }

    [Fact]
    public async Task Vote_of_a_player_who_declined_the_offer_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{VotingGameId}/votes", new CastTraitorVoteDto(WellKnownUsers.SeventhExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == VotingGameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.ThirdExplorer).Vote.Should().BeNull();
        stored.Status.Should().Be(TraitorGameStatus.Voting);
    }

    [Fact]
    public async Task Vote_in_a_game_that_does_not_exist_is_rejected_and_no_vote_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var voteCountBefore = arrangeContext.TraitorGames.SelectMany(game => game.Players).Count(player => player.Vote != null);

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{Guid.NewGuid()}/votes", new CastTraitorVoteDto(WellKnownUsers.SeventhExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.SelectMany(game => game.Players).Count(player => player.Vote != null).Should().Be(voteCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_vote_in_a_traitor_game()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{VotingGameId}/votes", new CastTraitorVoteDto(WellKnownUsers.SeventhExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_vote_in_a_traitor_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{VotingGameId}/votes", new CastTraitorVoteDto(WellKnownUsers.SeventhExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Check_after_the_end_of_the_task_phase_starts_the_voting()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/traitor-games/{EndedTaskPhaseGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == EndedTaskPhaseGameId);
        stored.Status.Should().Be(TraitorGameStatus.Voting);
        stored.VotingStartedAt.Should().Be(stored.TasksEndAt);
    }

    [Fact]
    public async Task Check_of_the_voting_by_a_player_who_declined_the_offer_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/traitor-games/{EndedTaskPhaseGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == EndedTaskPhaseGameId).Status.Should().Be(TraitorGameStatus.InProgress);
    }

    [Fact]
    public async Task Check_of_the_voting_in_a_game_that_does_not_exist_is_rejected_and_no_voting_starts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var votingCountBefore = arrangeContext.TraitorGames.Count(game => game.Status == TraitorGameStatus.Voting);

        var response = await client.PostAsync($"/api/games/traitor-games/{Guid.NewGuid()}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Count(game => game.Status == TraitorGameStatus.Voting).Should().Be(votingCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_check_the_voting_of_a_traitor_game()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/traitor-games/{EndedTaskPhaseGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_check_the_voting_of_a_traitor_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/traitor-games/{EndedTaskPhaseGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
