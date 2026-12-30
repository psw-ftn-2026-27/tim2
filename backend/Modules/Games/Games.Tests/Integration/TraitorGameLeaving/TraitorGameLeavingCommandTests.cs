using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorGameVoting;
using Games.Domain.TraitorGames;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorGameLeaving;

public class TraitorGameLeavingCommandTests : BaseIntegrationTest
{
    public TraitorGameLeavingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static readonly Guid GameInProgressId = TraitorGameSeed.SynagogueEveningGameInProgressWithSecondExplorer.Id;
    // SeventhExplorer, the traitor, and EighthExplorer have not voted yet.
    private static readonly Guid VotingGameId = TraitorGameSeed.SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Id;

    private static string LeaveUrl(Guid gameId)
    {
        return $"/api/games/traitor-games/{gameId}/leave";
    }

    [Fact]
    public async Task Leaving_of_a_player_of_the_team_is_written_and_the_game_goes_on()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync(LeaveUrl(GameInProgressId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameInProgressId);
        stored.Status.Should().Be(TraitorGameStatus.InProgress);
        stored.LastLeftAt.Should().NotBeNull();
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SecondExplorer).LeftAt.Should().Be(stored.LastLeftAt);
    }

    [Fact]
    public async Task Leaving_of_the_traitor_before_their_vote_writes_the_cancelled_game_and_when_it_was_cancelled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.PostAsync(LeaveUrl(VotingGameId), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == VotingGameId);
        stored.Status.Should().Be(TraitorGameStatus.Cancelled);
        stored.CancelledAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    // The next two tests are the two orders of the same race. Without LastLeftAt each request would change only its own
    // player's row, so the vote would be stored for a player who is no longer in the game.
    [Fact]
    public async Task Vote_for_a_player_who_is_leaving_at_the_same_time_is_turned_away_when_the_leaving_is_saved_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var game = lateContext.TraitorGames.Single(game => game.Id == VotingGameId);
        await client.PostAsync(LeaveUrl(VotingGameId), null);
        game.CastVote(WellKnownUsers.SeventhExplorer, WellKnownUsers.EighthExplorer, DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == VotingGameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.EighthExplorer).LeftAt.Should().NotBeNull();
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SeventhExplorer).Vote.Should().BeNull();
    }

    [Fact]
    public async Task Leaving_at_the_same_time_as_a_vote_for_the_player_is_turned_away_when_the_vote_is_saved_first()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var game = lateContext.TraitorGames.Single(game => game.Id == VotingGameId);
        await client.PostAsJsonAsync($"/api/games/traitor-games/{VotingGameId}/votes", new CastTraitorVoteDto(WellKnownUsers.EighthExplorer));
        game.Leave(WellKnownUsers.EighthExplorer, DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == VotingGameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.EighthExplorer).LeftAt.Should().BeNull();
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SeventhExplorer).Vote.Should().Be(new TraitorVote(WellKnownUsers.EighthExplorer));
    }

    [Fact]
    public async Task Leaving_of_a_player_who_is_not_in_the_game_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync(LeaveUrl(GameInProgressId), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameInProgressId);
        stored.Status.Should().Be(TraitorGameStatus.InProgress);
        stored.LastLeftAt.Should().BeNull();
        stored.Players.Should().OnlyContain(player => player.LeftAt == null);
    }

    [Fact]
    public async Task Leaving_a_game_that_does_not_exist_is_rejected_and_no_leaving_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var leftCountBefore = arrangeContext.TraitorGames.SelectMany(game => game.Players).Count(player => player.LeftAt != null);

        var response = await client.PostAsync(LeaveUrl(Guid.NewGuid()), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.SelectMany(game => game.Players).Count(player => player.LeftAt != null).Should().Be(leftCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_leave_a_traitor_game()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(LeaveUrl(GameInProgressId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_leave_a_traitor_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(LeaveUrl(GameInProgressId), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
