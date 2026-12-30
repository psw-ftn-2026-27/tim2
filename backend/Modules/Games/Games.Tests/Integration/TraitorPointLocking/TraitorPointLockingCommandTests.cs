using System.Net;
using FluentAssertions;
using Games.Domain.TraitorGames;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorPointLocking;

public class TraitorPointLockingCommandTests : BaseIntegrationTest
{
    public TraitorPointLockingCommandTests(GamesApiFactory factory) : base(factory) { }

    // FourthExplorer is the traitor and stands at the synagogue, in range of RetiredSynagogueGarden.
    private static readonly Guid GameId = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock.Id;

    private static string LockUrl(Guid quizId)
    {
        return $"/api/games/traitor-games/{GameId}/points/{quizId}/locks";
    }

    [Fact]
    public async Task Traitor_within_range_locks_the_point_and_the_lock_and_its_activation_are_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.PostAsync(LockUrl(QuizSeed.RetiredSynagogueGarden.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == GameId);
        var pointLock = stored.PointLocks.Single(pointLock => pointLock.QuizId == QuizSeed.RetiredSynagogueGarden.Id);
        pointLock.PlayersInRangeIds.Should().Contain(WellKnownUsers.FourthExplorer);
        stored.LastPointLockedAt.Should().Be(pointLock.ActivatedAt);
    }

    // SeventhExplorer is the traitor of that game.
    [Fact]
    public async Task Lock_after_the_traitor_is_gone_cancels_the_game_and_is_not_written()
    {
        var gameId = TraitorGameSeed.SynagogueEveningGameInVotingWithTraitorGoneForFiveMinutes.Id;
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/traitor-games/{gameId}/points/{QuizSeed.PublishedSynagogue.Id}/locks", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.TraitorGames.Single(game => game.Id == gameId);
        stored.Status.Should().Be(TraitorGameStatus.Cancelled);
        stored.PointLocks.Should().BeEmpty();
    }

    // SixthExplorer has no saved position.
    [Fact]
    public async Task Lock_without_a_saved_position_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        int lockCount;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            lockCount = arrangeContext.TraitorGames.Single(game => game.Id == GameId).PointLocks.Count;
        }

        var response = await client.PostAsync(LockUrl(QuizSeed.RetiredSynagogueGarden.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == GameId).PointLocks.Should().HaveCount(lockCount);
    }

    [Fact]
    public async Task Lock_from_outside_the_range_of_the_point_is_rejected_and_nothing_is_written()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.PostAsync(LockUrl(QuizSeed.PublishedNameOfMaryChurch.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == GameId).PointLocks
            .Should().NotContain(pointLock => pointLock.QuizId == QuizSeed.PublishedNameOfMaryChurch.Id);
    }

    // The locks are in their own table; without LastPointLockedAt both would pass, though only one lock is left.
    [Fact]
    public async Task Second_of_two_simultaneous_locks_of_the_same_game_is_turned_away()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        using var lateContext = Factory.CreateContext<GamesDbContext>();
        var game = lateContext.TraitorGames.Single(game => game.Id == GameId);
        await client.PostAsync(LockUrl(QuizSeed.RetiredSynagogueGarden.Id), null);
        game.LockPoint(WellKnownUsers.FourthExplorer, QuizSeed.PublishedNameOfMaryChurch.Id, [WellKnownUsers.FourthExplorer], DateTime.UtcNow);

        var save = () => lateContext.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.TraitorGames.Single(game => game.Id == GameId).PointLocks
            .Should().NotContain(pointLock => pointLock.QuizId == QuizSeed.PublishedNameOfMaryChurch.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_lock_a_point()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(LockUrl(QuizSeed.RetiredSynagogueGarden.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_lock_a_point()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(LockUrl(QuizSeed.RetiredSynagogueGarden.Id), null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
