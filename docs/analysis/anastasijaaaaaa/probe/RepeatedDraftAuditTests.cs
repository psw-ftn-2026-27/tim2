using System.Net.Http.Json;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.Audit;

// Both pass while the remaining problems of solution C exist.
public class RepeatedDraftAuditTests : BaseIntegrationTest
{
    public RepeatedDraftAuditTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Moved_draft_removes_the_player_who_stands_at_the_old_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var seeded = SocialChallengeRunSeed.RepeatedParkReadingStillActive;

        var response = await client.PostAsync($"/api/games/challenges/{seeded.ChallengeId}/checks", null);

        response.EnsureSuccessStatusCode();
        using var context = Factory.CreateContext<GamesDbContext>();
        context.SocialChallengeRuns.Single(run => run.Id == seeded.Id).Participants.Should().BeEmpty();
    }

    [Fact]
    public async Task Xp_history_shows_the_draft_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var history = await client.GetStringAsync("/api/games/xp-history?pageSize=100");

        System.Text.RegularExpressions.Regex.Unescape(history).Should().Contain("Tajni susret na tvrđavi");
    }
}
