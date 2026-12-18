using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PersonalGoals;
using Games.Domain.PersonalGoals;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PersonalGoals;

public class PersonalGoalsCommandTests : BaseIntegrationTest
{
    private static readonly Guid GoalPlayer = PersonalGoalSeed.XpHistoryPlayersCollectXpSetBeforeAllGains.PlayerId;
    private static readonly Guid FullPlayer = PersonalGoalSeed.FullPlayersCollectXp.PlayerId;

    public PersonalGoalsCommandTests(GamesApiFactory factory) : base(factory) { }

    // A whole day, so the deadline is read back from the database exactly as sent.
    private static CreatePersonalGoalDto CreateRequest() => new(GoalType.SolveQuizzes, 3, DateTime.UtcNow.Date.AddDays(14));

    private static UpdatePersonalGoalDto UpdateRequest() => new(25, DateTime.UtcNow.Date.AddDays(45));

    [Fact]
    public async Task Player_sets_a_goal_and_it_is_stored_as_theirs_with_its_type_target_value_and_deadline()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var request = CreateRequest();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore + 1);
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == createdId);
        stored.PlayerId.Should().Be(GoalPlayer);
        stored.Type.Should().Be(request.Type);
        stored.TargetValue.Should().Be(request.TargetValue);
        stored.Deadline.Should().Be(request.Deadline);
        stored.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Player_with_five_active_goals_cannot_set_a_sixth_and_nothing_is_stored()
    {
        var client = Factory.CreateClientFor(FullPlayer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", CreateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_set_a_goal()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", CreateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_set_a_goal()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", CreateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_changes_the_deadline_and_target_value_of_an_active_goal_and_the_change_is_stored()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var seeded = PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral;
        var request = UpdateRequest();

        var response = await client.PutAsJsonAsync($"/api/games/personal-goals/{seeded.Id}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == seeded.Id);
        stored.TargetValue.Should().Be(request.TargetValue);
        stored.Deadline.Should().Be(request.Deadline);
        stored.Type.Should().Be(seeded.Type);
        stored.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Target_value_below_the_progress_is_rejected_and_the_goal_stays_the_same()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var seeded = PersonalGoalSeed.XpHistoryPlayersCollectXpSetBeforeAllGains;
        // The XP history player has gains of more than 1 XP after the goal was set.
        var request = UpdateRequest() with { TargetValue = 1 };

        var response = await client.PutAsJsonAsync($"/api/games/personal-goals/{seeded.Id}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == seeded.Id);
        stored.TargetValue.Should().Be(seeded.TargetValue);
        stored.Deadline.Should().Be(seeded.Deadline);
        stored.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Changing_a_goal_of_another_player_is_rejected_as_missing_and_the_goal_stays_the_same()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var seeded = PersonalGoalSeed.OtherPlayersActiveCollectXp;

        var response = await client.PutAsJsonAsync($"/api/games/personal-goals/{seeded.Id}", UpdateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == seeded.Id);
        stored.TargetValue.Should().Be(seeded.TargetValue);
        stored.Deadline.Should().Be(seeded.Deadline);
    }

    [Fact]
    public async Task Anonymous_user_cannot_change_a_goal()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            $"/api/games/personal-goals/{PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral.Id}", UpdateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_change_a_goal()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(
            $"/api/games/personal-goals/{PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral.Id}", UpdateRequest(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Player_deletes_an_active_goal_and_it_is_gone()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var seeded = PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.DeleteAsync($"/api/games/personal-goals/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore - 1);
        assertContext.PersonalGoals.Should().NotContain(goal => goal.Id == seeded.Id);
    }

    [Fact]
    public async Task Deleting_an_expired_goal_is_rejected_and_the_goal_stays()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var seeded = PersonalGoalSeed.XpHistoryPlayersSocialChallengesExpiredAtTheEndOfNovember;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.DeleteAsync($"/api/games/personal-goals/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore);
        assertContext.PersonalGoals.Should().Contain(goal => goal.Id == seeded.Id);
    }

    [Fact]
    public async Task Deleting_a_goal_of_another_player_is_rejected_as_missing_and_the_goal_stays()
    {
        var client = Factory.CreateClientFor(GoalPlayer, "explorer");
        var seeded = PersonalGoalSeed.OtherPlayersActiveCollectXp;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.DeleteAsync($"/api/games/personal-goals/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore);
        assertContext.PersonalGoals.Should().Contain(goal => goal.Id == seeded.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_goal()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/personal-goals/{PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_goal()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/games/personal-goals/{PersonalGoalSeed.XpHistoryPlayersLocationChallengesSetAfterTheCathedral.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
