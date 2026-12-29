using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.PeakConquestBrowsing;
using Games.Domain.PeakConquests;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PeakConquestBrowsing;

public class PeakConquestBrowsingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/published-peak-conquests";

    public PeakConquestBrowsingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_only_the_published_conquests()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = PeakConquestSeed.All.Where(seeded => seeded.Status == PeakConquestStatus.Published).ToList();

        var conquests = await client.GetFromJsonAsync<PageResult<PublishedPeakConquestSummaryDto>>($"{Url}?pageSize=100", JsonOptions);

        conquests!.TotalCount.Should().Be(expected.Count);
        conquests.Items.Should().BeEquivalentTo(expected.Select(seeded =>
            new PublishedPeakConquestSummaryDto(seeded.Id, seeded.Name, seeded.Difficulty, seeded.Challenges.Count)));
    }

    // The messages of this conquest have only ASCII letters, so they would appear in the body as they are written.
    [Fact]
    public async Task Conquest_details_show_the_challenges_and_the_minimum_team_size_without_the_completion_messages()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = PeakConquestSeed.PublishedForTeamOfThree;

        var body = await client.GetStringAsync($"{Url}/{seeded.Id}");

        var conquest = JsonSerializer.Deserialize<PublishedPeakConquestDto>(body, JsonOptions)!;
        conquest.Description.Should().Be(seeded.Description);
        conquest.MinimumTeamSize.Should().Be(seeded.Challenges.Max(challenge => challenge.Content.RequiredParticipants));
        conquest.Challenges.Select(challenge => challenge.Name).Should().Equal(seeded.Challenges.Select(challenge => challenge.Content.Name));
        body.Should().NotContainAny(seeded.Challenges.Select(challenge => challenge.Content.CompletionMessage));
    }

    [Fact]
    public async Task Conquest_that_is_not_published_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"{Url}/{PeakConquestSeed.Retired.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_browse_conquests()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_browse_conquests_as_an_explorer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
