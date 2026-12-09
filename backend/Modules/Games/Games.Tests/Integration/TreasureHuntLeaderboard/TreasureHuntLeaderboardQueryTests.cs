using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.TreasureHuntLeaderboard;
using Games.Domain.TreasureHuntAttempts;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TreasureHuntLeaderboard;

public class TreasureHuntLeaderboardQueryTests : BaseIntegrationTest
{
    public TreasureHuntLeaderboardQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Leaderboard_lists_only_completed_attempts_by_duration_with_the_earlier_completion_first_and_each_on_its_own_place()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var treasureHunt = TreasureHuntSeed.RetiredQuay;
        var expected = TreasureHuntAttemptSeed.All
            .Where(attempt => attempt.TreasureHuntId == treasureHunt.Id && attempt.Status == TreasureHuntAttemptStatus.Completed)
            .OrderBy(attempt => attempt.CompletedAt!.Value - attempt.StartedAt)
            .ThenBy(attempt => attempt.CompletedAt)
            .ToList();

        var leaderboard = await client.GetFromJsonAsync<TreasureHuntLeaderboardDto>($"/api/games/treasure-hunts/{treasureHunt.Id}/leaderboard", JsonOptions);

        leaderboard!.Entries.TotalCount.Should().Be(expected.Count);
        leaderboard.Entries.Items.Select(entry => entry.Place).Should().Equal(Enumerable.Range(1, expected.Count));
        leaderboard.Entries.Items.Select(entry => entry.DurationInSeconds)
            .Should().Equal(expected.Select(attempt => (int)Math.Round((attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds)));
        leaderboard.Entries.Items.Zip(expected).Should().OnlyContain(pair =>
            Math.Abs((pair.First.CompletedAt - pair.Second.CompletedAt!.Value).TotalMilliseconds) < 1);
    }

    // The emails are the ones IdentityReseed puts into the identity schema; SeventhExplorer is not there.
    [Fact]
    public async Task Each_player_is_shown_by_a_masked_email_or_as_unknown_and_only_the_rows_of_the_current_player_are_marked()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var treasureHunt = TreasureHuntSeed.RetiredQuay;
        var maskedEmails = new Dictionary<Guid, string>
        {
            [WellKnownUsers.Explorer] = "e***@test.com",
            [WellKnownUsers.SecondExplorer] = "s***@test.com",
            [WellKnownUsers.ThirdExplorer] = "t***@test.com"
        };
        var expected = TreasureHuntAttemptSeed.All
            .Where(attempt => attempt.TreasureHuntId == treasureHunt.Id && attempt.Status == TreasureHuntAttemptStatus.Completed)
            .OrderBy(attempt => attempt.CompletedAt!.Value - attempt.StartedAt)
            .ThenBy(attempt => attempt.CompletedAt)
            .Select(attempt => (Player: maskedEmails.GetValueOrDefault(attempt.PlayerId, "Unknown player"), IsCurrentPlayer: attempt.PlayerId == WellKnownUsers.SecondExplorer))
            .ToList();

        var leaderboard = await client.GetFromJsonAsync<TreasureHuntLeaderboardDto>($"/api/games/treasure-hunts/{treasureHunt.Id}/leaderboard", JsonOptions);

        leaderboard!.Entries.Items.Select(entry => (entry.Player, entry.IsCurrentPlayer)).Should().Equal(expected);
        leaderboard.Entries.Items.Should().NotContain(entry => entry.Player.Contains("explorer@test.com"));
    }

    [Fact]
    public async Task Statistics_count_an_attempt_past_its_deadline_as_abandoned_and_one_within_its_deadline_only_as_started_and_average_only_completed_attempts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var treasureHunt = TreasureHuntSeed.PublishedFortress;
        var now = DateTime.UtcNow;
        var attempts = TreasureHuntAttemptSeed.All.Where(attempt => attempt.TreasureHuntId == treasureHunt.Id).ToList();
        var completedDurations = attempts
            .Where(attempt => attempt.Status == TreasureHuntAttemptStatus.Completed)
            .Select(attempt => (attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds)
            .ToList();
        var completedCount = completedDurations.Count;
        var abandonedCount = attempts.Count(attempt => attempt.Status != TreasureHuntAttemptStatus.Completed && !attempt.IsInProgress(now));

        var leaderboard = await client.GetFromJsonAsync<TreasureHuntLeaderboardDto>($"/api/games/treasure-hunts/{treasureHunt.Id}/leaderboard", JsonOptions);

        var statistics = leaderboard!.Statistics;
        statistics.StartedCount.Should().Be(attempts.Count);
        statistics.CompletedCount.Should().Be(completedCount);
        statistics.AbandonedCount.Should().Be(abandonedCount);
        statistics.CompletedPercentage.Should().Be((int)Math.Round(completedCount * 100.0 / attempts.Count));
        statistics.FastestDurationInSeconds.Should().Be((int)Math.Round(completedDurations.Min()));
        statistics.AverageDurationInSeconds.Should().Be((int)Math.Round(completedDurations.Average()));
    }

    [Fact]
    public async Task Treasure_hunt_without_attempts_has_zero_counts_and_no_percentage_or_durations()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var treasureHunt = TreasureHuntSeed.ArchivedLimanPark;

        var leaderboard = await client.GetFromJsonAsync<TreasureHuntLeaderboardDto>($"/api/games/treasure-hunts/{treasureHunt.Id}/leaderboard", JsonOptions);

        leaderboard!.IsLocked.Should().BeTrue();
        leaderboard.Statistics.Should().Be(new TreasureHuntStatisticsDto(0, 0, 0, null, null, null));
        leaderboard.Entries.Items.Should().BeEmpty();
        leaderboard.Entries.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Draft_treasure_hunt_has_no_leaderboard()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges.Id}/leaderboard");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Missing_treasure_hunt_has_no_leaderboard()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/treasure-hunts/{Guid.NewGuid()}/leaderboard");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_a_leaderboard()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/games/treasure-hunts/{TreasureHuntSeed.RetiredQuay.Id}/leaderboard");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
