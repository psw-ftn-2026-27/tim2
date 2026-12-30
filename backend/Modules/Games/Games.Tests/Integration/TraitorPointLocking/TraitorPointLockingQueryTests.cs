using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TraitorPointLocking;
using Games.Domain.TraitorGames;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TraitorPointLocking;

public class TraitorPointLockingQueryTests : BaseIntegrationTest
{
    public TraitorPointLockingQueryTests(GamesApiFactory factory) : base(factory) { }

    // FourthExplorer is the traitor and stands at the synagogue. PublishedSynagogue is locked, PublishedFreedomSquare
    // is about to be, and one lock is left.
    [Fact]
    public async Task Traitor_gets_every_point_of_the_game_with_its_distance_its_lock_the_reason_and_the_locks_left()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var seeded = TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock;
        var pending = seeded.PointLocks.Single(pointLock => pointLock.QuizId == QuizSeed.PublishedFreedomSquare.Id);

        var options = await client.GetFromJsonAsync<TraitorLockOptionsDto>($"/api/games/traitor-games/{seeded.Id}/lock-options", JsonOptions);

        options!.RemainingLocks.Should().Be(seeded.Locks().RemainingLocks());
        options.Points.Select(point => point.QuizId).Should().BeEquivalentTo(
            seeded.Players.SelectMany(player => player.Tasks).Select(task => task.QuizId).Distinct());
        var free = options.Points.Single(point => point.QuizId == QuizSeed.RetiredSynagogueGarden.Id);
        free.MetersToRange.Should().Be(0);
        free.IsLocked.Should().BeFalse();
        free.RefusalReason.Should().BeNull();
        var locked = options.Points.Single(point => point.QuizId == QuizSeed.PublishedSynagogue.Id);
        locked.IsLocked.Should().BeTrue();
        locked.RefusalReason.Should().Be(TraitorLockRefusalMessage.For(TraitorLockRefusal.PointLockedOrPending));
        var pendingPoint = options.Points.Single(point => point.QuizId == QuizSeed.PublishedFreedomSquare.Id);
        pendingPoint.IsLocked.Should().BeFalse();
        pendingPoint.LockStartsAt.Should().BeCloseTo(pending.StartsAt, TimeSpan.FromMilliseconds(1));
        pendingPoint.RefusalReason.Should().NotBeNull();
        options.Points.Single(point => point.QuizId == QuizSeed.PublishedNameOfMaryChurch.Id).MetersToRange.Should().BePositive();
    }

    [Fact]
    public async Task Points_to_lock_are_refused_to_a_player_who_is_not_the_traitor()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningGameInProgressWithActiveAndPendingLock.Id}/lock-options");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // SeventhExplorer is the traitor of this game, whose task phase has ended.
    [Fact]
    public async Task Points_to_lock_are_refused_outside_the_task_phase()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.GetAsync($"/api/games/traitor-games/{TraitorGameSeed.SynagogueEveningGameWithEndedTaskPhase.Id}/lock-options");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
