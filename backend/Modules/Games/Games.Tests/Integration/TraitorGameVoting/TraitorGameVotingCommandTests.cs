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

namespace Games.Tests.Integration.TraitorGameVoting;

public class TraitorGameVotingCommandTests : BaseIntegrationTest
{
    public TraitorGameVotingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static readonly Guid VotingGameId = TraitorGameSeed.SynagogueEveningGameInVotingAwaitingOnlyEighthExplorer.Id;
    private static readonly Guid EndedTaskPhaseGameId = TraitorGameSeed.SynagogueEveningGameWithEndedTaskPhase.Id;
    private static readonly Guid LockedPointsGameId = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock.Id;
    private static readonly Guid TraitorGoneGameId = TraitorGameSeed.SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Id;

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

    // Without LastVotedAt each vote changes only its own player's row, so both last votes would be stored without
    // seeing each other, and neither would finish the game.
    [Fact]
    public async Task Second_of_two_simultaneous_votes_of_different_players_is_turned_away()
    {
        var gameId = TraitorGameSeed.SynagogueEveningGameInVotingAwaitingSeventhAndEighthExplorer.Id;
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var game = lateContext.TraitorGames.Single(game => game.Id == gameId);
        await client.PostAsJsonAsync($"/api/games/traitor-games/{gameId}/votes", new CastTraitorVoteDto(WellKnownUsers.SeventhExplorer));
        game.CastVote(WellKnownUsers.SeventhExplorer, WellKnownUsers.SecondExplorer, DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == gameId);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.EighthExplorer).Vote.Should().Be(new TraitorVote(WellKnownUsers.SeventhExplorer));
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.SeventhExplorer).Vote.Should().BeNull();
    }

    [Fact]
    public async Task Vote_of_the_traitor_who_comes_back_after_five_minutes_cancels_the_game_and_is_not_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/traitor-games/{TraitorGoneGameId}/votes", new CastTraitorVoteDto(WellKnownUsers.SecondExplorer));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == TraitorGoneGameId);
        stored.Status.Should().Be(TraitorGameStatus.Cancelled);
        stored.Players.Should().OnlyContain(player => player.Vote == null);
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

    // The late check must not be recorded as the traitor's presence before the game notices their absence.
    [Fact]
    public async Task Late_check_of_the_traitor_cancels_the_game_at_the_end_of_the_allowed_absence()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");
        DateTime lastSeenAt;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            var game = arrangeContext.TraitorGames.Single(game => game.Id == TraitorGoneGameId);
            lastSeenAt = game.Players.Single(player => player.PlayerId == WellKnownUsers.SeventhExplorer).LastSeenAt!.Value;
        }

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGoneGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == TraitorGoneGameId);
        stored.Status.Should().Be(TraitorGameStatus.Cancelled);
        stored.CancelledAt.Should().Be(lastSeenAt + stored.Settings.TraitorAbsenceLimit);
    }

    // ThirdExplorer is not in the game, so their check must not be the one that cancels it.
    [Fact]
    public async Task Check_of_a_player_outside_the_game_is_rejected_and_does_not_cancel_a_game_whose_traitor_is_gone()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/traitor-games/{TraitorGoneGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == TraitorGoneGameId);
        stored.Status.Should().Be(TraitorGameStatus.Voting);
    }

    [Fact]
    public async Task Check_of_the_traitor_in_time_writes_their_presence()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var gameId = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock.Id;
        DateTime? seenBefore;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            var game = arrangeContext.TraitorGames.Single(game => game.Id == gameId);
            seenBefore = game.Players.Single(player => player.PlayerId == WellKnownUsers.FourthExplorer).LastSeenAt;
        }

        var response = await client.PostAsync($"/api/games/traitor-games/{gameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == gameId);
        stored.Status.Should().Be(TraitorGameStatus.InProgress);
        stored.Players.Single(player => player.PlayerId == WellKnownUsers.FourthExplorer).LastSeenAt.Should().BeAfter(seenBefore!.Value);
    }

    // One lock has started and the other is still pending. Of the players only FourthExplorer has a saved position at the
    // synagogue.
    [Fact]
    public async Task First_check_after_the_start_of_a_lock_writes_the_players_in_range_and_leaves_a_pending_lock_unrecorded()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/traitor-games/{LockedPointsGameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == LockedPointsGameId);
        stored.PointLocks.Should().HaveCount(2);
        stored.PointLocks.Single(pointLock => pointLock.QuizId == QuizSeed.PublishedSynagogue.Id).PlayersInRangeAtStartIds
            .Should().Equal(WellKnownUsers.FourthExplorer);
        stored.PointLocks.Single(pointLock => pointLock.QuizId == QuizSeed.PublishedFreedomSquare.Id).PlayersInRangeAtStartIds
            .Should().BeNull();
    }

    [Fact]
    public async Task Check_of_a_game_with_a_lock_on_a_deleted_quiz_passes_and_leaves_the_lock_unrecorded()
    {
        var gameId = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveLockOnDeletedQuiz.Id;
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/traitor-games/{gameId}/voting-checks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == gameId).PointLocks
            .Should().ContainSingle().Which.PlayersInRangeAtStartIds.Should().BeNull();
    }

    // The locks are in their own table; without LastLockStartRecordedAt the late record would replace the first one.
    [Fact]
    public async Task Second_of_two_simultaneous_records_of_the_start_of_a_lock_is_turned_away()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var game = lateContext.TraitorGames.Single(game => game.Id == LockedPointsGameId);
        await client.PostAsync($"/api/games/traitor-games/{LockedPointsGameId}/voting-checks", null);
        game.RecordPlayersAtLockStart(QuizSeed.PublishedSynagogue.Id, [WellKnownUsers.SecondExplorer], DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == LockedPointsGameId).PointLocks
            .Single(pointLock => pointLock.QuizId == QuizSeed.PublishedSynagogue.Id).PlayersInRangeAtStartIds
            .Should().Equal(WellKnownUsers.FourthExplorer);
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
